using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class RejectJoinRequestCommandHandlerTests
{
    private readonly Mock<ITeamJoinRequestRepository> _joinRequestRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly RejectJoinRequestCommandHandler _handler;

    public RejectJoinRequestCommandHandlerTests()
    {
        _handler = new RejectJoinRequestCommandHandler(
            _joinRequestRepo.Object,
            _memberRepo.Object,
            _notificationService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenRequestNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _joinRequestRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TeamJoinRequest?)null);

        var command = new RejectJoinRequestCommand(Guid.NewGuid(), Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenRequestAlreadyProcessed_ThrowsConflictException()
    {
        // Arrange
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Status = JoinRequestStatus.Approved };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);

        var command = new RejectJoinRequestCommand(joinRequest.Id, Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenRejecterNotMember_ThrowsForbiddenException()
    {
        // Arrange
        var rejectingUserId = Guid.NewGuid();
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Status = JoinRequestStatus.Pending };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, rejectingUserId)).ReturnsAsync((TeamMember?)null);

        var command = new RejectJoinRequestCommand(joinRequest.Id, rejectingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenValid_SetsRejectedAndNotifies()
    {
        // Arrange
        var rejectingUserId = Guid.NewGuid();
        var applicantId = Guid.NewGuid();
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), UserId = applicantId, Status = JoinRequestStatus.Pending };
        var rejecter = new TeamMember { UserId = rejectingUserId, Status = MemberStatus.Active, Role = Roles.TeamManager };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, rejectingUserId)).ReturnsAsync(rejecter);

        var command = new RejectJoinRequestCommand(joinRequest.Id, rejectingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        joinRequest.Status.Should().Be(JoinRequestStatus.Rejected);
        _notificationService.Verify(n => n.SendAsync(
            applicantId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TeamJoinRequestRejected, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenModeratorRejects_Succeeds()
    {
        // Arrange
        var rejectingUserId = Guid.NewGuid();
        var joinRequest = new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), UserId = Guid.NewGuid(), Status = JoinRequestStatus.Pending };
        var rejecter = new TeamMember { UserId = rejectingUserId, Status = MemberStatus.Active, Role = Roles.TeamModerator };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(joinRequest.Id)).ReturnsAsync(joinRequest);
        _memberRepo.Setup(r => r.GetAsync(joinRequest.TeamId, rejectingUserId)).ReturnsAsync(rejecter);

        var command = new RejectJoinRequestCommand(joinRequest.Id, rejectingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        joinRequest.Status.Should().Be(JoinRequestStatus.Rejected);
    }
}
