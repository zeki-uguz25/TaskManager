using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Queries;

namespace TaskManager.Tests.Unit.Teams;

public class GetAllTeamsQueryHandlerTests
{
    private readonly Mock<ITeamRepository> _teamRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly GetAllTeamsQueryHandler _handler;

    public GetAllTeamsQueryHandlerTests()
    {
        var config = new ConfigurationBuilder().Build();
        _handler = new GetAllTeamsQueryHandler(_teamRepo.Object, _memberRepo.Object, _cache.Object, config);
    }

    [Fact]
    public async Task Handle_WhenNoFilter_ReturnsAllTeams()
    {
        var teams = new List<Team>
        {
            new() { Id = Guid.NewGuid(), Name = "A", Code = "AAAA1111" },
            new() { Id = Guid.NewGuid(), Name = "B", Code = "BBBB2222" }
        };

        _teamRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(teams);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(It.IsAny<Guid>())).ReturnsAsync(new List<TeamMember>());

        var result = await _handler.Handle(new GetAllTeamsQuery(null), CancellationToken.None);

        result.Teams.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_WhenNameFilter_SearchesByName()
    {
        var teams = new List<Team> { new() { Id = Guid.NewGuid(), Name = "Alpha", Code = "ALPH1234" } };

        _teamRepo.Setup(r => r.SearchByNameAsync("Alpha")).ReturnsAsync(teams);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(It.IsAny<Guid>())).ReturnsAsync(new List<TeamMember>());

        var result = await _handler.Handle(new GetAllTeamsQuery("Alpha"), CancellationToken.None);

        result.Teams.Should().HaveCount(1);
        _teamRepo.Verify(r => r.SearchByNameAsync("Alpha"), Times.Once);
        _teamRepo.Verify(r => r.GetAllAsync(), Times.Never);
    }
}
