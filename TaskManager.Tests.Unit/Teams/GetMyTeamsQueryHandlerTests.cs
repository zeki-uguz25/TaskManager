using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Queries;

namespace TaskManager.Tests.Unit.Teams;

public class GetMyTeamsQueryHandlerTests
{
    private readonly Mock<ITeamRepository> _teamRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly GetMyTeamsQueryHandler _handler;

    public GetMyTeamsQueryHandlerTests()
    {
        _handler = new GetMyTeamsQueryHandler(_teamRepo.Object, _memberRepo.Object);
    }

    [Fact]
    public async Task Handle_ReturnsTeamsWithActiveMemberCount()
    {
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var teams = new List<Team> { new() { Id = teamId, Name = "Team A", Code = "CODE1234" } };
        var members = new List<TeamMember>
        {
            new() { Status = MemberStatus.Active },
            new() { Status = MemberStatus.Active },
            new() { Status = MemberStatus.Passive }
        };

        _teamRepo.Setup(r => r.GetTeamsByUserIdAsync(userId)).ReturnsAsync(teams);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(members);

        var result = await _handler.Handle(new GetMyTeamsQuery(userId), CancellationToken.None);

        result.Teams.Should().HaveCount(1);
        result.Teams.First().MemberCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_WhenNoTeams_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        _teamRepo.Setup(r => r.GetTeamsByUserIdAsync(userId)).ReturnsAsync(new List<Team>());

        var result = await _handler.Handle(new GetMyTeamsQuery(userId), CancellationToken.None);

        result.Teams.Should().BeEmpty();
    }
}
