using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class KickMemberCommandHandlerTests
{
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly KickMemberCommandHandler _handler;

    public KickMemberCommandHandlerTests()
    {
        _handler = new KickMemberCommandHandler(
            _memberRepo.Object,
            _notificationService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenRequesterNotMember_ThrowsForbiddenException()
    {
        // Arrange
        _memberRepo.Setup(r => r.GetAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ReturnsAsync((TeamMember?)null);

        var command = new KickMemberCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenTargetNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var requester = new TeamMember { UserId = requestingUserId, Status = MemberStatus.Active, Role = Roles.TeamManager };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetUserId)).ReturnsAsync((TeamMember?)null);

        var command = new KickMemberCommand(teamId, targetUserId, requestingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenKickingManager_ThrowsForbiddenException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var requester = new TeamMember { UserId = requestingUserId, Status = MemberStatus.Active, Role = Roles.TeamManager };
        var target = new TeamMember { UserId = targetUserId, Status = MemberStatus.Active, Role = Roles.TeamManager };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetUserId)).ReturnsAsync(target);

        var command = new KickMemberCommand(teamId, targetUserId, requestingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenModeratorKicksModerator_ThrowsForbiddenException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var requester = new TeamMember { UserId = requestingUserId, Status = MemberStatus.Active, Role = Roles.TeamModerator };
        var target = new TeamMember { UserId = targetUserId, Status = MemberStatus.Active, Role = Roles.TeamModerator };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetUserId)).ReturnsAsync(target);

        var command = new KickMemberCommand(teamId, targetUserId, requestingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenManagerKicksMember_SetsTargetPassiveAndNotifies()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var requester = new TeamMember { UserId = requestingUserId, Status = MemberStatus.Active, Role = Roles.TeamManager };
        var target = new TeamMember { UserId = targetUserId, Status = MemberStatus.Active, Role = Roles.TeamMember };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetUserId)).ReturnsAsync(target);

        var command = new KickMemberCommand(teamId, targetUserId, requestingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        target.Status.Should().Be(MemberStatus.Passive);
        _memberRepo.Verify(r => r.Update(target), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

        _notificationService.Verify(n => n.SendAsync(
            targetUserId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.KickedFromTeam, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenManagerKicksModerator_SetsTargetPassive()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var requester = new TeamMember { UserId = requestingUserId, Status = MemberStatus.Active, Role = Roles.TeamManager };
        var target = new TeamMember { UserId = targetUserId, Status = MemberStatus.Active, Role = Roles.TeamModerator };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetUserId)).ReturnsAsync(target);

        var command = new KickMemberCommand(teamId, targetUserId, requestingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        target.Status.Should().Be(MemberStatus.Passive);
    }
}
