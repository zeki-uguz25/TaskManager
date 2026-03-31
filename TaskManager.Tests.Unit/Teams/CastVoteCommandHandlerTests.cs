using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class CastVoteCommandHandlerTests
{
    private readonly Mock<IManagerVoteRepository> _voteRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly CastVoteCommandHandler _handler;

    public CastVoteCommandHandlerTests()
    {
        _handler = new CastVoteCommandHandler(
            _voteRepo.Object,
            _memberRepo.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenSessionNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _voteRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((ManagerVote?)null);

        var command = new CastVoteCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenSessionNotInProgress_ThrowsNotFoundException()
    {
        // Arrange
        var session = new ManagerVote { Id = Guid.NewGuid(), Status = VoteStatus.Completed, Votes = new List<Vote>() };

        _voteRepo.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);

        var command = new CastVoteCommand(session.Id, Guid.NewGuid(), Guid.NewGuid(), true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenVoterNotManager_ThrowsForbiddenException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var session = new ManagerVote { Id = Guid.NewGuid(), Status = VoteStatus.InProgress, Votes = new List<Vote>() };
        var voter = new TeamMember { UserId = userId, Role = Roles.TeamMember };

        _voteRepo.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);
        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync(voter);

        var command = new CastVoteCommand(session.Id, teamId, userId, true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyVoted_ThrowsConflictException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var session = new ManagerVote
        {
            Id = Guid.NewGuid(),
            Status = VoteStatus.InProgress,
            Votes = new List<Vote> { new() { UserId = userId } }
        };
        var voter = new TeamMember { UserId = userId, Role = Roles.TeamManager };

        _voteRepo.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);
        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync(voter);

        var command = new CastVoteCommand(session.Id, teamId, userId, true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenValid_AddsVote()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var session = new ManagerVote
        {
            Id = Guid.NewGuid(),
            Status = VoteStatus.InProgress,
            TargetManagerId = Guid.NewGuid(),
            Votes = new List<Vote>()
        };
        var voter = new TeamMember { UserId = userId, Role = Roles.TeamManager };

        _voteRepo.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);
        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync(voter);
        _memberRepo.Setup(r => r.GetManagersByTeamIdAsync(teamId))
            .ReturnsAsync(new List<TeamMember> { voter, new() { UserId = Guid.NewGuid(), Role = Roles.TeamManager } });

        var command = new CastVoteCommand(session.Id, teamId, userId, true);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        session.Votes.Should().HaveCount(1);
        session.Votes.First().UserId.Should().Be(userId);
        session.Votes.First().VoteChoice.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenAllManagersVotedAndYesWins_DemotesTargetManager()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var targetManagerId = Guid.NewGuid();
        var session = new ManagerVote
        {
            Id = Guid.NewGuid(),
            Status = VoteStatus.InProgress,
            TargetManagerId = targetManagerId,
            Votes = new List<Vote>()
        };
        var voter = new TeamMember { UserId = userId, Role = Roles.TeamManager };
        var targetMember = new TeamMember { UserId = targetManagerId, Role = Roles.TeamManager };

        _voteRepo.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);
        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync(voter);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetManagerId)).ReturnsAsync(targetMember);
        _memberRepo.Setup(r => r.GetManagersByTeamIdAsync(teamId))
            .ReturnsAsync(new List<TeamMember> { voter }); // sadece 1 manager

        var command = new CastVoteCommand(session.Id, teamId, userId, true);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        session.Status.Should().Be(VoteStatus.Completed);
        session.Result.Should().BeTrue();
        targetMember.Role.Should().Be(Roles.TeamMember);
        _memberRepo.Verify(r => r.Update(targetMember), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAllManagersVotedAndNoWins_DoesNotDemote()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var targetManagerId = Guid.NewGuid();
        var session = new ManagerVote
        {
            Id = Guid.NewGuid(),
            Status = VoteStatus.InProgress,
            TargetManagerId = targetManagerId,
            Votes = new List<Vote>()
        };
        var voter = new TeamMember { UserId = userId, Role = Roles.TeamManager };
        var targetMember = new TeamMember { UserId = targetManagerId, Role = Roles.TeamManager };

        _voteRepo.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);
        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync(voter);
        _memberRepo.Setup(r => r.GetAsync(teamId, targetManagerId)).ReturnsAsync(targetMember);
        _memberRepo.Setup(r => r.GetManagersByTeamIdAsync(teamId))
            .ReturnsAsync(new List<TeamMember> { voter });

        var command = new CastVoteCommand(session.Id, teamId, userId, false);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        session.Status.Should().Be(VoteStatus.Completed);
        session.Result.Should().BeFalse();
        targetMember.Role.Should().Be(Roles.TeamManager);
        _memberRepo.Verify(r => r.Update(targetMember), Times.Never);
    }
}
