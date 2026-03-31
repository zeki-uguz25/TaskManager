using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class JoinTeamCommandHandlerTests
{
    private readonly Mock<ITeamRepository> _teamRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<ITeamJoinRequestRepository> _joinRequestRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly JoinTeamCommandHandler _handler;

    public JoinTeamCommandHandlerTests()
    {
        _handler = new JoinTeamCommandHandler(
            _teamRepo.Object,
            _memberRepo.Object,
            _joinRequestRepo.Object,
            _notificationService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTeamNotFound_ThrowsNotFoundException()
    {
        _teamRepo.Setup(r => r.GetByCodeAsync(It.IsAny<string>())).ReturnsAsync((Team?)null);

        var act = () => _handler.Handle(new JoinTeamCommand("ABCD1234", Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyMember_ThrowsConflictException()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var userId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByCodeAsync(It.IsAny<string>())).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(team.Id))
            .ReturnsAsync(new List<TeamMember> { new() { UserId = Guid.NewGuid(), Status = MemberStatus.Active, Role = Roles.TeamMember } });
        _memberRepo.Setup(r => r.IsMemberAsync(team.Id, userId)).ReturnsAsync(true);

        var act = () => _handler.Handle(new JoinTeamCommand("ABCD1234", userId), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenPendingRequestExists_ThrowsConflictException()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var userId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByCodeAsync(It.IsAny<string>())).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(team.Id))
            .ReturnsAsync(new List<TeamMember> { new() { UserId = Guid.NewGuid(), Status = MemberStatus.Active, Role = Roles.TeamManager } });
        _memberRepo.Setup(r => r.IsMemberAsync(team.Id, userId)).ReturnsAsync(false);
        _joinRequestRepo.Setup(r => r.GetPendingRequestAsync(team.Id, userId))
            .ReturnsAsync(new TeamJoinRequest());

        var act = () => _handler.Handle(new JoinTeamCommand("ABCD1234", userId), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenValid_CreatesJoinRequestAndNotifiesManagers()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var userId = Guid.NewGuid();
        var managerId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByCodeAsync(It.IsAny<string>())).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(team.Id))
            .ReturnsAsync(new List<TeamMember> { new() { UserId = managerId, Status = MemberStatus.Active, Role = Roles.TeamManager } });
        _memberRepo.Setup(r => r.IsMemberAsync(team.Id, userId)).ReturnsAsync(false);
        _joinRequestRepo.Setup(r => r.GetPendingRequestAsync(team.Id, userId)).ReturnsAsync((TeamJoinRequest?)null);
        _memberRepo.Setup(r => r.GetManagersByTeamIdAsync(team.Id))
            .ReturnsAsync(new List<TeamMember> { new() { UserId = managerId } });

        await _handler.Handle(new JoinTeamCommand("ABCD1234", userId), CancellationToken.None);

        _joinRequestRepo.Verify(r => r.AddAsync(It.IsAny<TeamJoinRequest>()), Times.Once);
        _notificationService.Verify(n => n.SendAsync(managerId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TeamJoinRequestReceived, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNoActiveMembers_AndFormerMember_RejoinsAsManager()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var userId = Guid.NewGuid();
        var formerMember = new TeamMember { UserId = userId, Status = MemberStatus.Passive, Role = Roles.TeamMember };

        _teamRepo.Setup(r => r.GetByCodeAsync(It.IsAny<string>())).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(team.Id))
            .ReturnsAsync(new List<TeamMember> { formerMember });

        await _handler.Handle(new JoinTeamCommand("ABCD1234", userId), CancellationToken.None);

        formerMember.Status.Should().Be(MemberStatus.Active);
        formerMember.Role.Should().Be(Roles.TeamManager);
        _memberRepo.Verify(r => r.Update(formerMember), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNoActiveMembers_AndNotFormerMember_ThrowsForbiddenException()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var userId = Guid.NewGuid();
        var otherMember = new TeamMember { UserId = Guid.NewGuid(), Status = MemberStatus.Passive };

        _teamRepo.Setup(r => r.GetByCodeAsync(It.IsAny<string>())).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(team.Id))
            .ReturnsAsync(new List<TeamMember> { otherMember });

        var act = () => _handler.Handle(new JoinTeamCommand("ABCD1234", userId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
