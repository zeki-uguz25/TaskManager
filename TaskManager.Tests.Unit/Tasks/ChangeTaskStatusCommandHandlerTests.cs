using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class ChangeTaskStatusCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITaskAssignmentRepository> _assignmentRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IPerformanceService> _performanceService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ChangeTaskStatusCommandHandler _handler;

    public ChangeTaskStatusCommandHandlerTests()
    {
        _performanceService.Setup(x => x.RecordTaskCompletedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<TaskImportance>(), It.IsAny<DateTime?>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _performanceService.Setup(x => x.RecordTaskRejectedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        _handler = new ChangeTaskStatusCommandHandler(
            _taskRepo.Object,
            _assignmentRepo.Object,
            _teamAccess.Object,
            _notificationService.Object,
            _performanceService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

        var command = new ChangeTaskStatusCommand(Guid.NewGuid(), Guid.NewGuid(), "approve", null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotTeamMember_ThrowsForbiddenException()
    {
        // Arrange
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Assignments = new List<TaskAssignment>() };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(false);

        var command = new ChangeTaskStatusCommand(task.Id, Guid.NewGuid(), "approve", null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenApprove_NotInReview_ThrowsConflictException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Status = Domain.Enums.TaskStatus.InProgress,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);

        var command = new ChangeTaskStatusCommand(task.Id, userId, "approve", null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenManagerApproves_SetsCompleted()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Status = Domain.Enums.TaskStatus.AwaitingManagerApproval,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);

        var command = new ChangeTaskStatusCommand(task.Id, userId, "approve", null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Status.Should().Be(Domain.Enums.TaskStatus.Completed);
        task.CompletedAt.Should().NotBeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenManagerRejects_SetsRejectedAndNotifiesAssignees()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Test Task",
            Status = Domain.Enums.TaskStatus.AwaitingManagerApproval,
            Assignments = new List<TaskAssignment> { new() { UserId = assigneeId } }
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);

        var command = new ChangeTaskStatusCommand(task.Id, userId, "reject", "Kalite yetersiz");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Status.Should().Be(Domain.Enums.TaskStatus.Rejected);
        task.RejectionReason.Should().Be("Kalite yetersiz");

        _notificationService.Verify(n => n.SendAsync(
            assigneeId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TaskRejected, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenReopen_SetsInProgress()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Status = Domain.Enums.TaskStatus.Rejected,
            RejectionReason = "Eski sebep",
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);

        var command = new ChangeTaskStatusCommand(task.Id, userId, "reopen", null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Status.Should().Be(Domain.Enums.TaskStatus.InProgress);
        task.RejectionReason.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenReopen_TaskNotRejectedOrPassive_ThrowsConflictException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Status = Domain.Enums.TaskStatus.InProgress,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);

        var command = new ChangeTaskStatusCommand(task.Id, userId, "reopen", null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenInvalidAction_ThrowsValidationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);

        var command = new ChangeTaskStatusCommand(task.Id, userId, "invalid_action", null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<Exception>();
    }
}
