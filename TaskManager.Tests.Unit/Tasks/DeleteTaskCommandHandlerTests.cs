using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class DeleteTaskCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly DeleteTaskCommandHandler _handler;

    public DeleteTaskCommandHandlerTests()
    {
        _handler = new DeleteTaskCommandHandler(
            _taskRepo.Object,
            _teamAccess.Object,
            _notificationService.Object,
            _unitOfWork.Object);
    }

    // TEST 1: Silinmek istenen task veritabanında yoksa NotFoundException fırlatılmalı
    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>()))
            .ReturnsAsync((TaskItem?)null);

        var command = new DeleteTaskCommand(Guid.NewGuid(), Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    // TEST 2: Task bulundu ama isteği yapan kişi takımın manager'ı değilse ForbiddenException fırlatılmalı
    [Fact]
    public async Task Handle_WhenNotManager_ThrowsForbiddenException()
    {
        // Arrange
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Title = "Test" };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(false);

        var command = new DeleteTaskCommand(task.Id, Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // TEST 3: Her şey geçerliyse task soft delete edilmeli ve değişiklikler veritabanına kaydedilmeli
    [Fact]
    public async Task Handle_WhenValid_SoftDeletesTaskAndSaves()
    {
        // Arrange
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Test",
            Assignments = new List<TaskAssignment>(),
            SubTasks = new List<TaskItem>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(true);

        var command = new DeleteTaskCommand(task.Id, Guid.NewGuid());

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _taskRepo.Verify(r => r.SoftDelete(task), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // TEST 4: Task'ın alt task'ları (SubTask) varsa onlar da soft delete edilmeli
    [Fact]
    public async Task Handle_WhenHasSubTasks_SoftDeletesSubTasksToo()
    {
        // Arrange
        var sub1 = new TaskItem { Id = Guid.NewGuid(), Title = "Sub 1" };
        var sub2 = new TaskItem { Id = Guid.NewGuid(), Title = "Sub 2" };

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Parent",
            Assignments = new List<TaskAssignment>(),
            SubTasks = new List<TaskItem> { sub1, sub2 }
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(true);

        var command = new DeleteTaskCommand(task.Id, Guid.NewGuid());

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _taskRepo.Verify(r => r.SoftDelete(sub1), Times.Once);
        _taskRepo.Verify(r => r.SoftDelete(sub2), Times.Once);
    }

    // TEST 5: Task'a atanmış kullanıcılar varsa her birine ayrı ayrı silindi bildirimi gönderilmeli
    [Fact]
    public async Task Handle_WhenHasAssignees_SendsNotificationToEach()
    {
        // Arrange
        var assignee1 = Guid.NewGuid();
        var assignee2 = Guid.NewGuid();

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Test Task",
            SubTasks = new List<TaskItem>(),
            Assignments = new List<TaskAssignment>
            {
                new() { UserId = assignee1 },
                new() { UserId = assignee2 }
            }
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(true);

        var command = new DeleteTaskCommand(task.Id, Guid.NewGuid());

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _notificationService.Verify(n => n.SendAsync(
            assignee1,
            It.IsAny<string>(),
            It.IsAny<string>(),
            NotificationType.TaskDeleted,
            It.IsAny<CancellationToken>()), Times.Once);

        _notificationService.Verify(n => n.SendAsync(
            assignee2,
            It.IsAny<string>(),
            It.IsAny<string>(),
            NotificationType.TaskDeleted,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // TEST 6: Task'a atanmış hiç kimse yoksa bildirim servisi hiç çağrılmamalı
    [Fact]
    public async Task Handle_WhenNoAssignees_DoesNotSendNotification()
    {
        // Arrange
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "Test",
            Assignments = new List<TaskAssignment>(),
            SubTasks = new List<TaskItem>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(true);

        var command = new DeleteTaskCommand(task.Id, Guid.NewGuid());

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _notificationService.Verify(n => n.SendAsync(
            It.IsAny<Guid>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<NotificationType>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}
