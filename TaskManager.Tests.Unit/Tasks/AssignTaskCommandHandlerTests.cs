using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class AssignTaskCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITaskAssignmentRepository> _assignmentRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IPerformanceService> _performanceService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly AssignTaskCommandHandler _handler;

    public AssignTaskCommandHandlerTests()
    {
        _performanceService.Setup(x => x.RecordTaskParticipatedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<TaskImportance>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        _handler = new AssignTaskCommandHandler(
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

        var command = new AssignTaskCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenRequesterNotMember_ThrowsForbiddenException()
    {
        // Arrange
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Assignments = new List<TaskAssignment>() };
        var requestingUserId = Guid.NewGuid();

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(false);

        var command = new AssignTaskCommand(task.Id, Guid.NewGuid(), requestingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenMemberTriesToAssignMainTask_ThrowsForbiddenException()
    {
        // Arrange
        var requestingUserId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            ParentTaskId = null,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, requestingUserId)).ReturnsAsync(Roles.TeamMember);

        var command = new AssignTaskCommand(task.Id, Guid.NewGuid(), requestingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenTargetAlreadyAssigned_ThrowsConflictException()
    {
        // Arrange
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            ParentTaskId = null,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, targetUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, requestingUserId)).ReturnsAsync(Roles.TeamManager);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, targetUserId)).ReturnsAsync(Roles.TeamMember);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, targetUserId)).ReturnsAsync(true);

        var command = new AssignTaskCommand(task.Id, targetUserId, requestingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenMaxAssigneeReached_ThrowsConflictException()
    {
        // Arrange
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            ParentTaskId = null,
            MaxAssigneeCount = 1,
            Assignments = new List<TaskAssignment> { new() { UserId = Guid.NewGuid() } }
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, targetUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, requestingUserId)).ReturnsAsync(Roles.TeamManager);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, targetUserId)).ReturnsAsync(Roles.TeamMember);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, targetUserId)).ReturnsAsync(false);

        var command = new AssignTaskCommand(task.Id, targetUserId, requestingUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenValid_AddsAssignmentAndNotifiesTarget()
    {
        // Arrange
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Test Task",
            ParentTaskId = null,
            Status = Domain.Enums.TaskStatus.Unassigned,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, targetUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, requestingUserId)).ReturnsAsync(Roles.TeamManager);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, targetUserId)).ReturnsAsync(Roles.TeamMember);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, targetUserId)).ReturnsAsync(false);

        var command = new AssignTaskCommand(task.Id, targetUserId, requestingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _assignmentRepo.Verify(r => r.AddAsync(It.Is<TaskAssignment>(a => a.UserId == targetUserId)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _notificationService.Verify(n => n.SendAsync(
            targetUserId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TaskAssigned, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenTaskUnassigned_SetsInProgress()
    {
        // Arrange
        var requestingUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            ParentTaskId = null,
            Status = Domain.Enums.TaskStatus.Unassigned,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, targetUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, requestingUserId)).ReturnsAsync(Roles.TeamManager);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, targetUserId)).ReturnsAsync(Roles.TeamMember);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, targetUserId)).ReturnsAsync(false);

        var command = new AssignTaskCommand(task.Id, targetUserId, requestingUserId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Status.Should().Be(Domain.Enums.TaskStatus.InProgress);
        _taskRepo.Verify(r => r.Update(task), Times.Once);
    }
}
