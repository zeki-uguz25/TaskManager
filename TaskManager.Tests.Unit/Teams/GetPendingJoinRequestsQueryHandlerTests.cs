using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Queries;

namespace TaskManager.Tests.Unit.Teams;

public class GetPendingJoinRequestsQueryHandlerTests
{
    private readonly Mock<ITeamJoinRequestRepository> _joinRequestRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly GetPendingJoinRequestsQueryHandler _handler;

    public GetPendingJoinRequestsQueryHandlerTests()
    {
        _handler = new GetPendingJoinRequestsQueryHandler(_joinRequestRepo.Object, _memberRepo.Object);
    }

    [Fact]
    public async Task Handle_WhenNotMember_ThrowsForbiddenException()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync((TeamMember?)null);

        var act = () => _handler.Handle(new GetPendingJoinRequestsQuery(teamId, userId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenRegularMember_ThrowsForbiddenException()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _memberRepo.Setup(r => r.GetAsync(teamId, userId))
            .ReturnsAsync(new TeamMember { Status = MemberStatus.Active, Role = Roles.TeamMember });

        var act = () => _handler.Handle(new GetPendingJoinRequestsQuery(teamId, userId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenManager_ReturnsPendingRequests()
    {
        var teamId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var requests = new List<TeamJoinRequest>
        {
            new() { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), Status = JoinRequestStatus.Pending }
        };

        _memberRepo.Setup(r => r.GetAsync(teamId, managerId))
            .ReturnsAsync(new TeamMember { Status = MemberStatus.Active, Role = Roles.TeamManager });
        _joinRequestRepo.Setup(r => r.GetPendingByTeamIdAsync(teamId)).ReturnsAsync(requests);

        var result = await _handler.Handle(new GetPendingJoinRequestsQuery(teamId, managerId), CancellationToken.None);

        result.Requests.Should().HaveCount(1);
    }
}
