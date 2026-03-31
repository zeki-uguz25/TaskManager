using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Queries;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class GetTeamTasksQueryHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly GetTeamTasksQueryHandler _handler;

    public GetTeamTasksQueryHandlerTests()
    {
        _handler = new GetTeamTasksQueryHandler(_taskRepo.Object, _teamAccess.Object);
    }

    [Fact]
    public async Task Handle_WhenNotMember_ThrowsForbiddenException()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(false);

        var act = () => _handler.Handle(new GetTeamTasksQuery(teamId, userId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenMember_ReturnsTeamTasks()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var tasks = new List<TaskItem>
        {
            new() { Id = Guid.NewGuid(), Title = "T1", TeamId = teamId, Assignments = new List<TaskAssignment>() }
        };

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(true);
        _taskRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(tasks);

        var result = await _handler.Handle(new GetTeamTasksQuery(teamId, userId), CancellationToken.None);

        result.Tasks.Should().HaveCount(1);
        result.Tasks[0].TeamId.Should().Be(teamId);
    }
}
