using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class ChangeRoleCommandHandlerTests
{
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ChangeRoleCommandHandler _handler;

    public ChangeRoleCommandHandlerTests()
    {
        _handler = new ChangeRoleCommandHandler(
            _memberRepo.Object,
            _notificationService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenRequesterNotManager_ThrowsForbiddenException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var requester = new TeamMember { UserId = requestingUserId, Role = Roles.TeamModerator };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);

        var command = new ChangeRoleCommand(teamId, Guid.NewGuid(), requestingUserId, Roles.TeamModerator);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenNewRoleIsManager_ThrowsForbiddenException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var requester = new TeamMember { UserId = requestingUserId, Role = Roles.TeamManager };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);

        var command = new ChangeRoleCommand(teamId, Guid.NewGuid(), requestingUserId, Roles.TeamManager);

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
        var requester = new TeamMember { UserId = requestingUserId, Role = Roles.TeamManager };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetUserId)).ReturnsAsync((TeamMember?)null);

        var command = new ChangeRoleCommand(teamId, targetUserId, requestingUserId, Roles.TeamModerator);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenValid_ChangesRoleAndNotifies()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var requester = new TeamMember { UserId = requestingUserId, Role = Roles.TeamManager };
        var target = new TeamMember { UserId = targetUserId, Status = MemberStatus.Active, Role = Roles.TeamMember };

        _memberRepo.Setup(r => r.GetAsync(teamId, requestingUserId)).ReturnsAsync(requester);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetUserId)).ReturnsAsync(target);

        var command = new ChangeRoleCommand(teamId, targetUserId, requestingUserId, Roles.TeamModerator);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        target.Role.Should().Be(Roles.TeamModerator);
        _memberRepo.Verify(r => r.Update(target), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _notificationService.Verify(n => n.SendAsync(
            targetUserId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.RoleChanged, It.IsAny<CancellationToken>()), Times.Once);
    }
}
