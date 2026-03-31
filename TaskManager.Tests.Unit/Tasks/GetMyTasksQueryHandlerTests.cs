using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Queries;

namespace TaskManager.Tests.Unit.Tasks;

public class GetMyTasksQueryHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly GetMyTasksQueryHandler _handler;

    public GetMyTasksQueryHandlerTests()
    {
        _handler = new GetMyTasksQueryHandler(_taskRepo.Object);
    }

    [Fact]
    public async Task Handle_ReturnsTasksAssignedToUser()
    {
        var userId = Guid.NewGuid();
        var tasks = new List<TaskItem>
        {
            new() { Id = Guid.NewGuid(), Title = "T1", Assignments = new List<TaskAssignment>() },
            new() { Id = Guid.NewGuid(), Title = "T2", Assignments = new List<TaskAssignment>() }
        };
        _taskRepo.Setup(r => r.GetByAssignedUserAsync(userId)).ReturnsAsync(tasks);

        var result = await _handler.Handle(new GetMyTasksQuery(userId), CancellationToken.None);

        result.Tasks.Should().HaveCount(2);
        result.Tasks[0].Title.Should().Be("T1");
    }

    [Fact]
    public async Task Handle_WhenNoTasks_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        _taskRepo.Setup(r => r.GetByAssignedUserAsync(userId)).ReturnsAsync(new List<TaskItem>());

        var result = await _handler.Handle(new GetMyTasksQuery(userId), CancellationToken.None);

        result.Tasks.Should().BeEmpty();
    }
}
