using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class LeaveTeamCommandHandlerTests
{
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<ITeamRepository> _teamRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly LeaveTeamCommandHandler _handler;

    public LeaveTeamCommandHandlerTests()
    {
        _handler = new LeaveTeamCommandHandler(
            _memberRepo.Object,
            _teamRepo.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenMemberNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _memberRepo.Setup(r => r.GetAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ReturnsAsync((TeamMember?)null);

        var command = new LeaveTeamCommand(Guid.NewGuid(), Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenMemberNotActive_ThrowsNotFoundException()
    {
        // Arrange
        var member = new TeamMember { Status = MemberStatus.Passive };

        _memberRepo.Setup(r => r.GetAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ReturnsAsync(member);

        var command = new LeaveTeamCommand(Guid.NewGuid(), Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenValid_SetsMemberPassive()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var member = new TeamMember { UserId = userId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamMember };
        var otherMember = new TeamMember { UserId = Guid.NewGuid(), TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamMember };

        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync(member);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(new List<TeamMember> { otherMember });

        var command = new LeaveTeamCommand(teamId, userId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        member.Status.Should().Be(MemberStatus.Passive);
        _memberRepo.Verify(r => r.Update(member), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenLastMemberLeaves_SetsTeamInactive()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var member = new TeamMember { UserId = userId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamMember };
        var team = new Team { Id = teamId, IsActive = true };

        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync(member);
        // GetByTeamIdAsync sadece aktif üyeleri döndürür, ayrılan kullanıcı zaten pasife çekildi
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(new List<TeamMember>());
        _teamRepo.Setup(r => r.GetByIdAsync(teamId)).ReturnsAsync(team);

        var command = new LeaveTeamCommand(teamId, userId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        team.IsActive.Should().BeFalse();
        _teamRepo.Verify(r => r.Update(team), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenManagerLeaves_PromotesModerator()
    {
        // Arrange
        var managerId = Guid.NewGuid();
        var moderatorId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var manager = new TeamMember { UserId = managerId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamManager };
        var moderator = new TeamMember { UserId = moderatorId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamModerator, JoinedAt = DateTime.UtcNow.AddDays(-2) };
        var regularMember = new TeamMember { UserId = memberId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamMember, JoinedAt = DateTime.UtcNow.AddDays(-1) };

        _memberRepo.Setup(r => r.GetAsync(teamId, managerId)).ReturnsAsync(manager);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId))
            .ReturnsAsync(new List<TeamMember> { moderator, regularMember });

        var command = new LeaveTeamCommand(teamId, managerId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert — moderatör öncelikli olarak yönetici yapılmalı
        moderator.Role.Should().Be(Roles.TeamManager);
        _memberRepo.Verify(r => r.Update(moderator), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenManagerLeaves_NoModerator_PromotesOldestMember()
    {
        // Arrange
        var managerId = Guid.NewGuid();
        var oldMemberId = Guid.NewGuid();
        var newMemberId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var manager = new TeamMember { UserId = managerId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamManager };
        var oldMember = new TeamMember { UserId = oldMemberId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamMember, JoinedAt = DateTime.UtcNow.AddDays(-10) };
        var newMember = new TeamMember { UserId = newMemberId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamMember, JoinedAt = DateTime.UtcNow.AddDays(-1) };

        _memberRepo.Setup(r => r.GetAsync(teamId, managerId)).ReturnsAsync(manager);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId))
            .ReturnsAsync(new List<TeamMember> { newMember, oldMember });

        var command = new LeaveTeamCommand(teamId, managerId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert — en eski üye yönetici yapılmalı
        oldMember.Role.Should().Be(Roles.TeamManager);
        _memberRepo.Verify(r => r.Update(oldMember), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNonManagerLeaves_DoesNotPromoteAnyone()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var member = new TeamMember { UserId = userId, TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamMember };
        var manager = new TeamMember { UserId = Guid.NewGuid(), TeamId = teamId, Status = MemberStatus.Active, Role = Roles.TeamManager };

        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync(member);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(new List<TeamMember> { manager });

        var command = new LeaveTeamCommand(teamId, userId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert — manager'ın rolü değişmemeli
        manager.Role.Should().Be(Roles.TeamManager);
        _memberRepo.Verify(r => r.Update(manager), Times.Never);
    }
}
