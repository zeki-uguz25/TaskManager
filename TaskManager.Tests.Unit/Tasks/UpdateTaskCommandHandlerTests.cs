using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class UpdateTaskCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UpdateTaskCommandHandler _handler;

    public UpdateTaskCommandHandlerTests()
    {
        _handler = new UpdateTaskCommandHandler(
            _taskRepo.Object,
            _teamAccess.Object,
            _memberRepo.Object,
            _notificationService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

        var command = new UpdateTaskCommand(Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNeitherManagerNorCreator_ThrowsForbiddenException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), CreatedByUserId = Guid.NewGuid(), Assignments = new List<TaskAssignment>() };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, userId)).ReturnsAsync(false);

        var command = new UpdateTaskCommand(task.Id, userId, "New Title", null, null, null, null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenValid_UpdatesFieldsAndSaves()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Old Title",
            Importance = TaskImportance.Low,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, userId)).ReturnsAsync(true);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(task.TeamId)).ReturnsAsync(new List<TeamMember>());

        var command = new UpdateTaskCommand(task.Id, userId, "New Title", "New Desc", TaskImportance.High, 5, null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Title.Should().Be("New Title");
        task.Description.Should().Be("New Desc");
        task.Importance.Should().Be(TaskImportance.High);
        task.MaxAssigneeCount.Should().Be(5);
        _taskRepo.Verify(r => r.Update(task), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCreatorUpdates_Succeeds()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            CreatedByUserId = userId,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, userId)).ReturnsAsync(false);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(task.TeamId)).ReturnsAsync(new List<TeamMember>());

        var command = new UpdateTaskCommand(task.Id, userId, "Updated Title", null, null, null, null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        task.Title.Should().Be("Updated Title");
    }

    [Fact]
    public async Task Handle_WhenAssigneesExist_NotifiesThem()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Test",
            Importance = TaskImportance.Low,
            Assignments = new List<TaskAssignment> { new() { UserId = assigneeId } }
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, userId)).ReturnsAsync(true);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(task.TeamId)).ReturnsAsync(new List<TeamMember>());

        var command = new UpdateTaskCommand(task.Id, userId, "Updated", null, null, null, null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _notificationService.Verify(n => n.SendAsync(
            assigneeId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TaskUpdated, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenImportanceBecomesCritical_NotifiesAllTeamMembers()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var member1 = new TeamMember { UserId = Guid.NewGuid() };
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Test",
            Importance = TaskImportance.Low,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, userId)).ReturnsAsync(true);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(task.TeamId)).ReturnsAsync(new List<TeamMember> { member1 });

        var command = new UpdateTaskCommand(task.Id, userId, null, null, TaskImportance.Critical, null, null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _notificationService.Verify(n => n.SendAsync(
            member1.UserId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TaskUpdated, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAlreadyCriticalAndSetCriticalAgain_DoesNotNotifyTeam()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Importance = TaskImportance.Critical,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, userId)).ReturnsAsync(true);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(task.TeamId)).ReturnsAsync(new List<TeamMember>());

        var command = new UpdateTaskCommand(task.Id, userId, null, null, TaskImportance.Critical, null, null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert — zaten critical, tekrar bildirim gitmemeli
        _notificationService.Verify(n => n.SendAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.CriticalTaskCreated, It.IsAny<CancellationToken>()), Times.Never);
    }
}
