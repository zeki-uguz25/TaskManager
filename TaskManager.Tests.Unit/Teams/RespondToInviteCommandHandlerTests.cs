using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class RespondToInviteCommandHandlerTests
{
    private readonly Mock<ITeamJoinRequestRepository> _joinRequestRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly RespondToInviteCommandHandler _handler;

    public RespondToInviteCommandHandlerTests()
    {
        _handler = new RespondToInviteCommandHandler(
            _joinRequestRepo.Object,
            _memberRepo.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenInviteNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _joinRequestRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TeamJoinRequest?)null);

        var command = new RespondToInviteCommand(Guid.NewGuid(), Guid.NewGuid(), true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotAnInvite_ThrowsNotFoundException()
    {
        // Arrange
        var invite = new TeamJoinRequest { Id = Guid.NewGuid(), IsInvite = false };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(invite.Id)).ReturnsAsync(invite);

        var command = new RespondToInviteCommand(invite.Id, Guid.NewGuid(), true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenWrongUser_ThrowsForbiddenException()
    {
        // Arrange
        var invitedUserId = Guid.NewGuid();
        var invite = new TeamJoinRequest { Id = Guid.NewGuid(), IsInvite = true, UserId = invitedUserId, Status = JoinRequestStatus.Pending };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(invite.Id)).ReturnsAsync(invite);

        var command = new RespondToInviteCommand(invite.Id, Guid.NewGuid(), true); // farklı kullanıcı

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyProcessed_ThrowsConflictException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var invite = new TeamJoinRequest { Id = Guid.NewGuid(), IsInvite = true, UserId = userId, Status = JoinRequestStatus.Approved };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(invite.Id)).ReturnsAsync(invite);

        var command = new RespondToInviteCommand(invite.Id, userId, true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenAccepted_AddsMemberAndSetsApproved()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var invite = new TeamJoinRequest { Id = Guid.NewGuid(), IsInvite = true, UserId = userId, TeamId = Guid.NewGuid(), Status = JoinRequestStatus.Pending };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(invite.Id)).ReturnsAsync(invite);
        _memberRepo.Setup(r => r.GetAsync(invite.TeamId, userId)).ReturnsAsync((TeamMember?)null);

        var command = new RespondToInviteCommand(invite.Id, userId, true);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        invite.Status.Should().Be(JoinRequestStatus.Approved);
        _memberRepo.Verify(r => r.AddAsync(It.Is<TeamMember>(m =>
            m.UserId == userId && m.Role == Roles.TeamMember && m.Status == MemberStatus.Active)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAcceptedAndExistingMember_ReactivatesMember()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var invite = new TeamJoinRequest { Id = Guid.NewGuid(), IsInvite = true, UserId = userId, TeamId = Guid.NewGuid(), Status = JoinRequestStatus.Pending };
        var existingMember = new TeamMember { UserId = userId, Status = MemberStatus.Passive, Role = Roles.TeamModerator };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(invite.Id)).ReturnsAsync(invite);
        _memberRepo.Setup(r => r.GetAsync(invite.TeamId, userId)).ReturnsAsync(existingMember);

        var command = new RespondToInviteCommand(invite.Id, userId, true);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        existingMember.Status.Should().Be(MemberStatus.Active);
        existingMember.Role.Should().Be(Roles.TeamMember);
        _memberRepo.Verify(r => r.Update(existingMember), Times.Once);
        _memberRepo.Verify(r => r.AddAsync(It.IsAny<TeamMember>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenDeclined_SetsRejectedStatus()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var invite = new TeamJoinRequest { Id = Guid.NewGuid(), IsInvite = true, UserId = userId, TeamId = Guid.NewGuid(), Status = JoinRequestStatus.Pending };

        _joinRequestRepo.Setup(r => r.GetByIdAsync(invite.Id)).ReturnsAsync(invite);

        var command = new RespondToInviteCommand(invite.Id, userId, false);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        invite.Status.Should().Be(JoinRequestStatus.Rejected);
        _memberRepo.Verify(r => r.AddAsync(It.IsAny<TeamMember>()), Times.Never);
    }
}
