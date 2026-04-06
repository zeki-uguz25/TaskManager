using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class ApproveApplicationCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITaskApplicationRepository> _applicationRepo = new();
    private readonly Mock<ITaskAssignmentRepository> _assignmentRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IPerformanceService> _performanceService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ApproveApplicationCommandHandler _handler;

    public ApproveApplicationCommandHandlerTests()
    {
        _performanceService.Setup(x => x.RecordTaskParticipatedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<TaskImportance>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        _handler = new ApproveApplicationCommandHandler(
            _taskRepo.Object,
            _applicationRepo.Object,
            _assignmentRepo.Object,
            _teamAccess.Object,
            _notificationService.Object,
            _performanceService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenApplicationNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _applicationRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskApplication?)null);

        var command = new ApproveApplicationCommand(Guid.NewGuid(), Guid.NewGuid(), true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenApplicationAlreadyProcessed_ThrowsConflictException()
    {
        // Arrange
        var application = new TaskApplication { Id = Guid.NewGuid(), Status = ApplicationStatus.Approved };

        _applicationRepo.Setup(r => r.GetByIdAsync(application.Id)).ReturnsAsync(application);

        var command = new ApproveApplicationCommand(application.Id, Guid.NewGuid(), true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenRejected_SetsRejectedStatusAndNotifies()
    {
        // Arrange
        var applicantId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var application = new TaskApplication
        {
            Id = Guid.NewGuid(),
            TaskId = Guid.NewGuid(),
            UserId = applicantId,
            Status = ApplicationStatus.Pending
        };
        var task = new TaskItem
        {
            Id = application.TaskId,
            TeamId = Guid.NewGuid(),
            Title = "Test Task",
            Assignments = new List<TaskAssignment>()
        };

        _applicationRepo.Setup(r => r.GetByIdAsync(application.Id)).ReturnsAsync(application);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(application.TaskId)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, requestingUserId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, requestingUserId)).ReturnsAsync(false);

        var command = new ApproveApplicationCommand(application.Id, requestingUserId, false);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        application.Status.Should().Be(ApplicationStatus.Rejected);
        _notificationService.Verify(n => n.SendAsync(
            applicantId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TaskApplicationRejected, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenApproved_CreatesAssignmentAndNotifies()
    {
        // Arrange
        var applicantId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var application = new TaskApplication
        {
            Id = Guid.NewGuid(),
            TaskId = Guid.NewGuid(),
            UserId = applicantId,
            Status = ApplicationStatus.Pending
        };
        var task = new TaskItem
        {
            Id = application.TaskId,
            TeamId = Guid.NewGuid(),
            Title = "Test Task",
            Status = Domain.Enums.TaskStatus.Unassigned,
            Assignments = new List<TaskAssignment>()
        };

        _applicationRepo.Setup(r => r.GetByIdAsync(application.Id)).ReturnsAsync(application);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(application.TaskId)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, requestingUserId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, requestingUserId)).ReturnsAsync(false);

        var command = new ApproveApplicationCommand(application.Id, requestingUserId, true);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        application.Status.Should().Be(ApplicationStatus.Approved);
        _assignmentRepo.Verify(r => r.AddAsync(It.Is<TaskAssignment>(a => a.UserId == applicantId)), Times.Once);
        _notificationService.Verify(n => n.SendAsync(
            applicantId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TaskApplicationApproved, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenApprovedAndTaskUnassigned_SetsInProgress()
    {
        // Arrange
        var requestingUserId = Guid.NewGuid();
        var application = new TaskApplication
        {
            Id = Guid.NewGuid(),
            TaskId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Status = ApplicationStatus.Pending
        };
        var task = new TaskItem
        {
            Id = application.TaskId,
            TeamId = Guid.NewGuid(),
            Status = Domain.Enums.TaskStatus.Unassigned,
            Assignments = new List<TaskAssignment>()
        };

        _applicationRepo.Setup(r => r.GetByIdAsync(application.Id)).ReturnsAsync(application);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(application.TaskId)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, requestingUserId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, requestingUserId)).ReturnsAsync(Roles.TeamManager);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, requestingUserId)).ReturnsAsync(false);

        var command = new ApproveApplicationCommand(application.Id, requestingUserId, true);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Status.Should().Be(Domain.Enums.TaskStatus.InProgress);
    }
}
