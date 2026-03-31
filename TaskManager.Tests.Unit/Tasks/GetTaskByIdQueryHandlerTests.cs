using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Queries;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class GetTaskByIdQueryHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly GetTaskByIdQueryHandler _handler;

    public GetTaskByIdQueryHandlerTests()
    {
        _handler = new GetTaskByIdQueryHandler(_taskRepo.Object, _teamAccess.Object);
    }

    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

        var act = () => _handler.Handle(new GetTaskByIdQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotMember_ThrowsForbiddenException()
    {
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Assignments = new List<TaskAssignment>(), Applications = new List<TaskApplication>() };
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(false);

        var act = () => _handler.Handle(new GetTaskByIdQuery(task.Id, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenMemberNotManager_ReturnsTaskWithoutApplications()
    {
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Task",
            Assignments = new List<TaskAssignment>(),
            Applications = new List<TaskApplication> { new() { Id = Guid.NewGuid() } }
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, userId)).ReturnsAsync(false);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamMember);

        var result = await _handler.Handle(new GetTaskByIdQuery(task.Id, userId), CancellationToken.None);

        result.Task.Applications.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenManager_ReturnsTaskWithApplications()
    {
        var managerId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Task",
            Assignments = new List<TaskAssignment>(),
            Applications = new List<TaskApplication> { new() { Id = Guid.NewGuid(), UserId = Guid.NewGuid() } }
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, managerId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, managerId)).ReturnsAsync(true);

        var result = await _handler.Handle(new GetTaskByIdQuery(task.Id, managerId), CancellationToken.None);

        result.Task.Applications.Should().HaveCount(1);
    }
}
