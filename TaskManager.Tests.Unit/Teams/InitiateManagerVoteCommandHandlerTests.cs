using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class InitiateManagerVoteCommandHandlerTests
{
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<IManagerVoteRepository> _voteRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly InitiateManagerVoteCommandHandler _handler;

    public InitiateManagerVoteCommandHandlerTests()
    {
        _handler = new InitiateManagerVoteCommandHandler(
            _memberRepo.Object,
            _voteRepo.Object,
            _notificationService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenInitiatorNotManager_ThrowsForbiddenException()
    {
        var teamId = Guid.NewGuid();
        var initiatorId = Guid.NewGuid();

        _memberRepo.Setup(r => r.GetAsync(teamId, initiatorId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamMember });

        var cmd = new InitiateManagerVoteCommand(teamId, Guid.NewGuid(), initiatorId, "Vote");
        var act = () => _handler.Handle(cmd, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenInitiatorNotFound_ThrowsForbiddenException()
    {
        var teamId = Guid.NewGuid();
        var initiatorId = Guid.NewGuid();

        _memberRepo.Setup(r => r.GetAsync(teamId, initiatorId)).ReturnsAsync((TeamMember?)null);

        var cmd = new InitiateManagerVoteCommand(teamId, Guid.NewGuid(), initiatorId, "Vote");
        var act = () => _handler.Handle(cmd, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenTargetNotManager_ThrowsNotFoundException()
    {
        var teamId = Guid.NewGuid();
        var initiatorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        _memberRepo.Setup(r => r.GetAsync(teamId, initiatorId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamManager });
        _memberRepo.Setup(r => r.GetAsync(teamId, targetId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamMember });

        var cmd = new InitiateManagerVoteCommand(teamId, targetId, initiatorId, "Vote");
        var act = () => _handler.Handle(cmd, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenActiveVoteExists_ThrowsConflictException()
    {
        var teamId = Guid.NewGuid();
        var initiatorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        _memberRepo.Setup(r => r.GetAsync(teamId, initiatorId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamManager });
        _memberRepo.Setup(r => r.GetAsync(teamId, targetId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamManager });
        _voteRepo.Setup(r => r.GetActiveVoteForManagerAsync(teamId, targetId))
            .ReturnsAsync(new ManagerVote());

        var cmd = new InitiateManagerVoteCommand(teamId, targetId, initiatorId, "Vote");
        var act = () => _handler.Handle(cmd, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenValid_CreatesVoteAndNotifiesAllMembers()
    {
        var teamId = Guid.NewGuid();
        var initiatorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var member1 = Guid.NewGuid();
        var member2 = Guid.NewGuid();

        _memberRepo.Setup(r => r.GetAsync(teamId, initiatorId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamManager });
        _memberRepo.Setup(r => r.GetAsync(teamId, targetId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamManager });
        _voteRepo.Setup(r => r.GetActiveVoteForManagerAsync(teamId, targetId))
            .ReturnsAsync((ManagerVote?)null);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId))
            .ReturnsAsync(new List<TeamMember>
            {
                new() { UserId = member1 },
                new() { UserId = member2 }
            });

        var cmd = new InitiateManagerVoteCommand(teamId, targetId, initiatorId, "Vote Title");
        var result = await _handler.Handle(cmd, CancellationToken.None);

        result.VotingSessionId.Should().NotBeEmpty();
        _voteRepo.Verify(r => r.AddAsync(It.IsAny<ManagerVote>()), Times.Once);
        _notificationService.Verify(n => n.SendAsync(member1, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.ManagerVoteStarted, It.IsAny<CancellationToken>()), Times.Once);
        _notificationService.Verify(n => n.SendAsync(member2, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.ManagerVoteStarted, It.IsAny<CancellationToken>()), Times.Once);
    }
}
