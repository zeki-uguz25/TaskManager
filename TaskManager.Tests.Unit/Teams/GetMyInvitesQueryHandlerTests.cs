using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Queries;

namespace TaskManager.Tests.Unit.Teams;

public class GetMyInvitesQueryHandlerTests
{
    private readonly Mock<ITeamJoinRequestRepository> _joinRequestRepo = new();
    private readonly GetMyInvitesQueryHandler _handler;

    public GetMyInvitesQueryHandlerTests()
    {
        _handler = new GetMyInvitesQueryHandler(_joinRequestRepo.Object);
    }

    [Fact]
    public async Task Handle_ReturnsInvitesForUser()
    {
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var invites = new List<TeamJoinRequest>
        {
            new() { Id = Guid.NewGuid(), TeamId = teamId, UserId = userId, IsInvite = true, InvitedByUserId = Guid.NewGuid(),
                    Team = new Team { Id = teamId, Name = "My Team" } }
        };

        _joinRequestRepo.Setup(r => r.GetPendingInvitesByUserIdAsync(userId)).ReturnsAsync(invites);

        var result = await _handler.Handle(new GetMyInvitesQuery(userId), CancellationToken.None);

        result.Invites.Should().HaveCount(1);
        result.Invites.First().TeamName.Should().Be("My Team");
    }

    [Fact]
    public async Task Handle_WhenNoInvites_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        _joinRequestRepo.Setup(r => r.GetPendingInvitesByUserIdAsync(userId)).ReturnsAsync(new List<TeamJoinRequest>());

        var result = await _handler.Handle(new GetMyInvitesQuery(userId), CancellationToken.None);

        result.Invites.Should().BeEmpty();
    }
}
