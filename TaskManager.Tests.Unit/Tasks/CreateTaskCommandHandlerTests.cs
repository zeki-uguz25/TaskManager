using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Tasks.Services;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class CreateTaskCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<IChannelCreationService> _channelCreation = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ILogger<CreateTaskCommandHandler>> _logger = new();
    private readonly CreateTaskCommandHandler _handler;

    public CreateTaskCommandHandlerTests()
    {
        _handler = new CreateTaskCommandHandler(
            _taskRepo.Object,
            _teamAccess.Object,
            _memberRepo.Object,
            _channelCreation.Object,
            _notificationService.Object,
            _unitOfWork.Object,
            _logger.Object);
    }

    private CreateTaskCommand MainTaskCommand(Guid teamId, Guid userId, TaskImportance importance = TaskImportance.Medium)
        => new("Test Task", null, teamId, null, userId, importance, null, null);

    // TEST 1: İsteği yapan kullanıcı takımın aktif üyesi değilse task oluşturamaz, ForbiddenException fırlatılmalı
    [Fact]
    public async Task Handle_WhenNotTeamMember_ThrowsForbiddenException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(false);

        var command = MainTaskCommand(teamId, userId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // TEST 2: Üye takımda aktif ama manager değilse ana task (ParentTaskId yok) oluşturamaz, ForbiddenException fırlatılmalı
    [Fact]
    public async Task Handle_WhenNotManagerCreatesMainTask_ThrowsForbiddenException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(teamId, userId)).ReturnsAsync(false);

        var command = MainTaskCommand(teamId, userId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // TEST 3: Sub task oluşturulurken belirtilen parent task veritabanında yoksa NotFoundException fırlatılmalı
    [Fact]
    public async Task Handle_WhenParentTaskNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var parentTaskId = Guid.NewGuid();

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(teamId, userId)).ReturnsAsync(true);
        _taskRepo.Setup(r => r.GetByIdAsync(parentTaskId)).ReturnsAsync((TaskItem?)null);

        var command = new CreateTaskCommand("Sub Task", null, teamId, parentTaskId, userId, null, null, null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    // TEST 4: Bir sub task'ın altına yeni sub task eklenemez (en fazla 2 seviye), ConflictException fırlatılmalı
    [Fact]
    public async Task Handle_WhenSubTaskUnderSubTask_ThrowsConflictException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var parentTaskId = Guid.NewGuid();

        var parentTask = new TaskItem
        {
            Id = parentTaskId,
            TeamId = teamId,
            ParentTaskId = Guid.NewGuid() // zaten bir sub task
        };

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(teamId, userId)).ReturnsAsync(true);
        _taskRepo.Setup(r => r.GetByIdAsync(parentTaskId)).ReturnsAsync(parentTask);

        var command = new CreateTaskCommand("Sub Task", null, teamId, parentTaskId, userId, null, null, null);//hendle ı çalıştırdığımızda sub task ın altına bir task daha oluşturmak istediğimiz için hata alıyoruz.

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    // TEST 5: Normal üye (TeamMember rolü) sub task oluşturmaya çalışırsa ForbiddenException fırlatılmalı, sadece manager yapabilir
    [Fact]
    public async Task Handle_WhenMemberCreatesSubTask_ThrowsForbiddenException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var parentTaskId = Guid.NewGuid();

        var parentTask = new TaskItem { Id = parentTaskId, TeamId = teamId, ParentTaskId = null };

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(teamId, userId)).ReturnsAsync(false);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(teamId, userId)).ReturnsAsync(Roles.TeamMember);
        _taskRepo.Setup(r => r.GetByIdAsync(parentTaskId)).ReturnsAsync(parentTask);

        var command = new CreateTaskCommand("Sub Task", null, teamId, parentTaskId, userId, null, null, null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // TEST 6: Her şey geçerliyse task veritabanına eklenmeli, kaydedilmeli ve doğru başlık/durum ile dönmeli
    [Fact]
    public async Task Handle_WhenValid_AddsTaskAndSaves()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(teamId, userId)).ReturnsAsync(true);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(new List<TeamMember>());

        var command = MainTaskCommand(teamId, userId);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        _taskRepo.Verify(r => r.AddAsync(It.IsAny<TaskItem>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        result.Title.Should().Be("Test Task");
        result.Status.Should().Be("Unassigned");
    }

    // TEST 7: Critical önem derecesinde task oluşturulursa takımdaki tüm üyelere bildirim gönderilmeli
    [Fact]
    public async Task Handle_WhenCriticalTask_NotifiesAllTeamMembers()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var member1 = new TeamMember { UserId = Guid.NewGuid() };
        var member2 = new TeamMember { UserId = Guid.NewGuid() };

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(teamId, userId)).ReturnsAsync(true);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(new List<TeamMember> { member1, member2 });

        var command = MainTaskCommand(teamId, userId, TaskImportance.Critical);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _notificationService.Verify(n => n.SendAsync(
            member1.UserId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.CriticalTaskCreated, It.IsAny<CancellationToken>()), Times.Once);

        _notificationService.Verify(n => n.SendAsync(
            member2.UserId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.CriticalTaskCreated, It.IsAny<CancellationToken>()), Times.Once);
    }

    // TEST 8: Critical olmayan (Low, Medium vb.) bir task oluşturulursa hiç kimseye bildirim gönderilmemeli
    [Fact]
    public async Task Handle_WhenNonCriticalTask_DoesNotNotify()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamAccess.Setup(s => s.IsActiveMemberAsync(teamId, userId)).ReturnsAsync(true);
        _teamAccess.Setup(s => s.IsManagerAsync(teamId, userId)).ReturnsAsync(true);
        _memberRepo.Setup(r => r.GetByTeamIdAsync(teamId)).ReturnsAsync(new List<TeamMember>());

        var command = MainTaskCommand(teamId, userId, TaskImportance.Low);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _notificationService.Verify(n => n.SendAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<NotificationType>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
