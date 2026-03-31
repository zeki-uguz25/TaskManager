using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;

namespace TaskManager.Tests.Unit.Tasks;

public class ChangeAssignmentStatusCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITaskAssignmentRepository> _assignmentRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ChangeAssignmentStatusCommandHandler _handler;

    public ChangeAssignmentStatusCommandHandlerTests()
    {
        _handler = new ChangeAssignmentStatusCommandHandler(
            _taskRepo.Object,
            _assignmentRepo.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

        var command = new ChangeAssignmentStatusCommand(Guid.NewGuid(), Guid.NewGuid(), "done");

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotAssigned_ThrowsForbiddenException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid() };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _assignmentRepo.Setup(r => r.GetAsync(task.Id, userId)).ReturnsAsync((TaskAssignment?)null);

        var command = new ChangeAssignmentStatusCommand(task.Id, userId, "done");

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenDone_SetsAssignmentDone()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), ParentTaskId = null };
        var assignment = new TaskAssignment { UserId = userId, Status = AssignmentStatus.InProgress };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _assignmentRepo.Setup(r => r.GetAsync(task.Id, userId)).ReturnsAsync(assignment);
        _assignmentRepo.Setup(r => r.GetByTaskIdAsync(task.Id))
            .ReturnsAsync(new List<TaskAssignment> { assignment });

        var command = new ChangeAssignmentStatusCommand(task.Id, userId, "done");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        assignment.Status.Should().Be(AssignmentStatus.Done);
    }

    [Fact]
    public async Task Handle_WhenAllAssigneesDone_SetsTaskAwaitingManagerApproval()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), ParentTaskId = null, Status = Domain.Enums.TaskStatus.InProgress };
        var assignment = new TaskAssignment { UserId = userId, Status = AssignmentStatus.InProgress };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _assignmentRepo.Setup(r => r.GetAsync(task.Id, userId)).ReturnsAsync(assignment);
        _assignmentRepo.Setup(r => r.GetByTaskIdAsync(task.Id))
            .ReturnsAsync(new List<TaskAssignment> { assignment });

        var command = new ChangeAssignmentStatusCommand(task.Id, userId, "done");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Status.Should().Be(Domain.Enums.TaskStatus.AwaitingManagerApproval);
        _taskRepo.Verify(r => r.Update(task), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAllAssigneesDoneOnSubTask_SetsAwaitingModeratorApproval()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), ParentTaskId = Guid.NewGuid(), Status = Domain.Enums.TaskStatus.InProgress };
        var assignment = new TaskAssignment { UserId = userId, Status = AssignmentStatus.InProgress };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _assignmentRepo.Setup(r => r.GetAsync(task.Id, userId)).ReturnsAsync(assignment);
        _assignmentRepo.Setup(r => r.GetByTaskIdAsync(task.Id))
            .ReturnsAsync(new List<TaskAssignment> { assignment });

        var command = new ChangeAssignmentStatusCommand(task.Id, userId, "done");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Status.Should().Be(Domain.Enums.TaskStatus.AwaitingModeratorApproval);
    }

    [Fact]
    public async Task Handle_WhenNotAllDone_DoesNotChangeTaskStatus()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), ParentTaskId = null, Status = Domain.Enums.TaskStatus.InProgress };
        var myAssignment = new TaskAssignment { UserId = userId, Status = AssignmentStatus.InProgress };
        var otherAssignment = new TaskAssignment { UserId = Guid.NewGuid(), Status = AssignmentStatus.InProgress };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _assignmentRepo.Setup(r => r.GetAsync(task.Id, userId)).ReturnsAsync(myAssignment);
        _assignmentRepo.Setup(r => r.GetByTaskIdAsync(task.Id))
            .ReturnsAsync(new List<TaskAssignment> { myAssignment, otherAssignment });

        var command = new ChangeAssignmentStatusCommand(task.Id, userId, "done");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Status.Should().Be(Domain.Enums.TaskStatus.InProgress);
        _taskRepo.Verify(r => r.Update(It.IsAny<TaskItem>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenPassive_SetsAssignmentPassive()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid() };
        var assignment = new TaskAssignment { UserId = userId, Status = AssignmentStatus.InProgress };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _assignmentRepo.Setup(r => r.GetAsync(task.Id, userId)).ReturnsAsync(assignment);

        var command = new ChangeAssignmentStatusCommand(task.Id, userId, "passive");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        assignment.Status.Should().Be(AssignmentStatus.Passive);
    }

    [Fact]
    public async Task Handle_WhenReopen_SetsInProgressAndResetsTaskStatus()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), Status = Domain.Enums.TaskStatus.AwaitingManagerApproval };
        var assignment = new TaskAssignment { UserId = userId, Status = AssignmentStatus.Done };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _assignmentRepo.Setup(r => r.GetAsync(task.Id, userId)).ReturnsAsync(assignment);

        var command = new ChangeAssignmentStatusCommand(task.Id, userId, "reopen");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        assignment.Status.Should().Be(AssignmentStatus.InProgress);
        task.Status.Should().Be(Domain.Enums.TaskStatus.InProgress);
    }

    [Fact]
    public async Task Handle_WhenInvalidAction_ThrowsValidationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid() };
        var assignment = new TaskAssignment { UserId = userId };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _assignmentRepo.Setup(r => r.GetAsync(task.Id, userId)).ReturnsAsync(assignment);

        var command = new ChangeAssignmentStatusCommand(task.Id, userId, "invalid");

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<Exception>();
    }
}
