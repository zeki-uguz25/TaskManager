using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class ApproveJoinRequestCommandHandlerTests
{
    private readonly Mock<ITeamJoinRequestRepository> _joinRequestRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IEmailService> _emailService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ApproveJoinRequestCommandHandler _handler;

    public ApproveJoinRequestCommandHandlerTests()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskManager.Domain.Entities.User?)null);
        _emailService.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _handler = new ApproveJoinRequestCommandHandler(
            _joinRequestRepo.Object,
            _memberRepo.Object,
            _userRepo.Object,
            _notificationService.Object,
            _emailService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenRequestNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _joinRequestRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TeamJoinRequest?)null);

        var command = new ApproveJoinRequestCommand(Guid.NewGuid(), Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenApproverNotMember_ThrowsForbiddenException()
    {
        // Arrange
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), UserId = Guid.NewGuid() };
        var approvingUserId = Guid.NewGuid();

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, approvingUserId)).ReturnsAsync((TeamMember?)null);

        var command = new ApproveJoinRequestCommand(joinRequest.Id, approvingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenApproverIsRegularMember_ThrowsForbiddenException()
    {
        // Arrange
        var approvingUserId = Guid.NewGuid();
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), UserId = Guid.NewGuid() };
        var approver = new TeamMember { UserId = approvingUserId, Status = MemberStatus.Active, Role = Roles.TeamMember };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, approvingUserId)).ReturnsAsync(approver);

        var command = new ApproveJoinRequestCommand(joinRequest.Id, approvingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenModeratorApproves_SetsModeratorApprovedStatus()
    {
        // Arrange
        var approvingUserId = Guid.NewGuid();
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), UserId = Guid.NewGuid() };
        var approver = new TeamMember { UserId = approvingUserId, Status = MemberStatus.Active, Role = Roles.TeamModerator };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, approvingUserId)).ReturnsAsync(approver);

        var command = new ApproveJoinRequestCommand(joinRequest.Id, approvingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        joinRequest.Status.Should().Be(JoinRequestStatus.ModeratorApproved);
        joinRequest.ModeratorApprovedBy.Should().Be(approvingUserId);
        _notificationService.Verify(n => n.SendAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<NotificationType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenManagerApproves_AddsMemberAndNotifies()
    {
        // Arrange
        var approvingUserId = Guid.NewGuid();
        var applicantId = Guid.NewGuid();
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), UserId = applicantId };
        var approver = new TeamMember { UserId = approvingUserId, Status = MemberStatus.Active, Role = Roles.TeamManager };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, approvingUserId)).ReturnsAsync(approver);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, applicantId)).ReturnsAsync((TeamMember?)null);

        var command = new ApproveJoinRequestCommand(joinRequest.Id, approvingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        joinRequest.Status.Should().Be(JoinRequestStatus.Approved);
        _memberRepo.Verify(r => r.AddAsync(It.Is<TeamMember>(m =>
            m.UserId == applicantId && m.Role == Roles.TeamMember)), Times.Once);
        _notificationService.Verify(n => n.SendAsync(
            applicantId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TeamJoinRequestApproved, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenManagerApprovesExistingMember_ReactivatesMember()
    {
        // Arrange
        var approvingUserId = Guid.NewGuid();
        var applicantId = Guid.NewGuid();
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), UserId = applicantId };
        var approver = new TeamMember { UserId = approvingUserId, Status = MemberStatus.Active, Role = Roles.TeamManager };
        var existingMember = new TeamMember { UserId = applicantId, Status = MemberStatus.Passive };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, approvingUserId)).ReturnsAsync(approver);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, applicantId)).ReturnsAsync(existingMember);

        var command = new ApproveJoinRequestCommand(joinRequest.Id, approvingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        existingMember.Status.Should().Be(MemberStatus.Active);
        _memberRepo.Verify(r => r.Update(existingMember), Times.Once);
        _memberRepo.Verify(r => r.AddAsync(It.IsAny<TeamMember>()), Times.Never);
    }
}
