using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Queries;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Teams;

public class GetTeamByIdQueryHandlerTests
{
    private readonly Mock<ITeamRepository> _teamRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<IUserLookupService> _userLookup = new();
    private readonly GetTeamByIdQueryHandler _handler;

    public GetTeamByIdQueryHandlerTests()
    {
        _handler = new GetTeamByIdQueryHandler(_teamRepo.Object, _memberRepo.Object, _userLookup.Object);
    }

    [Fact]
    public async Task Handle_WhenTeamNotFound_ThrowsNotFoundException()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var act = () => _handler.Handle(new GetTeamByIdQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotMember_ThrowsForbiddenException()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByIdAsync(teamId)).ReturnsAsync(new Team { Id = teamId, Name = "T" });
        _memberRepo.Setup(r => r.IsMemberAsync(teamId, userId)).ReturnsAsync(false);

        var act = () => _handler.Handle(new GetTeamByIdQuery(teamId, userId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenValid_ReturnsTeamWithMembers()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var team = new Team { Id = teamId, Name = "My Team", Code = "CODE1234" };
        var members = new List<TeamMember> { new() { UserId = userId } };

        _teamRepo.Setup(r => r.GetByIdAsync(teamId)).ReturnsAsync(team);
        _memberRepo.Setup(r => r.IsMemberAsync(teamId, userId)).ReturnsAsync(true);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(members);
        _userLookup.Setup(s => s.GetUserInfoAsync(userId)).ReturnsAsync(new UserInfo(userId, "John", "john@test.com"));

        var result = await _handler.Handle(new GetTeamByIdQuery(teamId, userId), CancellationToken.None);

        result.Team.Name.Should().Be("My Team");
        result.Team.Members.Should().HaveCount(1);
        result.Team.Members.First().FullName.Should().Be("John");
    }
}
