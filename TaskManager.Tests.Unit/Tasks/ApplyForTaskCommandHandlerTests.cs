using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class ApplyForTaskCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITaskApplicationRepository> _applicationRepo = new();
    private readonly Mock<ITaskAssignmentRepository> _assignmentRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ApplyForTaskCommandHandler _handler;

    public ApplyForTaskCommandHandlerTests()
    {
        _handler = new ApplyForTaskCommandHandler(
            _taskRepo.Object,
            _applicationRepo.Object,
            _assignmentRepo.Object,
            _teamAccess.Object,
            _memberRepo.Object,
            _notificationService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>()))
            .ReturnsAsync((TaskItem?)null);

        var act = () => _handler.Handle(new ApplyForTaskCommand(Guid.NewGuid(), Guid.NewGuid(), null), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotMember_ThrowsForbiddenException()
    {
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Title = "T", Assignments = new List<TaskAssignment>() };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(false);

        var act = () => _handler.Handle(new ApplyForTaskCommand(task.Id, Guid.NewGuid(), null), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyAssigned_ThrowsConflictException()
    {
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Title = "T", Assignments = new List<TaskAssignment>() };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(true);

        var act = () => _handler.Handle(new ApplyForTaskCommand(task.Id, userId, null), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyApplied_ThrowsConflictException()
    {
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Title = "T", Assignments = new List<TaskAssignment>() };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);
        _applicationRepo.Setup(r => r.GetPendingAsync(task.Id, userId))
            .ReturnsAsync(new TaskApplication());

        var act = () => _handler.Handle(new ApplyForTaskCommand(task.Id, userId, null), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenMaxAssigneeReached_ThrowsConflictException()
    {
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "T",
            MaxAssigneeCount = 1,
            Assignments = new List<TaskAssignment> { new() { UserId = Guid.NewGuid() } }
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);
        _applicationRepo.Setup(r => r.GetPendingAsync(task.Id, userId)).ReturnsAsync((TaskApplication?)null);

        var act = () => _handler.Handle(new ApplyForTaskCommand(task.Id, userId, "note"), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenRegularMember_CreatesApplicationAndNotifiesManagers()
    {
        var userId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "T",
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);
        _applicationRepo.Setup(r => r.GetPendingAsync(task.Id, userId)).ReturnsAsync((TaskApplication?)null);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamMember);
        _memberRepo.Setup(r => r.GetManagersByTeamIdAsync(task.TeamId))
            .ReturnsAsync(new List<TeamMember> { new() { UserId = managerId } });

        await _handler.Handle(new ApplyForTaskCommand(task.Id, userId, "note"), CancellationToken.None);

        _applicationRepo.Verify(r => r.AddAsync(It.IsAny<TaskApplication>()), Times.Once);
        _notificationService.Verify(n => n.SendAsync(managerId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TaskApplicationReceived, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenManager_DirectlyAssigns()
    {
        var userId = Guid.NewGuid();
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            Title = "T",
            Status = Domain.Enums.TaskStatus.Unassigned,
            Assignments = new List<TaskAssignment>()
        };

        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _assignmentRepo.Setup(r => r.IsAssignedAsync(task.Id, userId)).ReturnsAsync(false);
        _applicationRepo.Setup(r => r.GetPendingAsync(task.Id, userId)).ReturnsAsync((TaskApplication?)null);
        _teamAccess.Setup(s => s.GetMemberRoleAsync(task.TeamId, userId)).ReturnsAsync(Roles.TeamManager);

        await _handler.Handle(new ApplyForTaskCommand(task.Id, userId, null), CancellationToken.None);

        _assignmentRepo.Verify(r => r.AddAsync(It.IsAny<TaskAssignment>()), Times.Once);
        _applicationRepo.Verify(r => r.AddAsync(It.IsAny<TaskApplication>()), Times.Never);
    }
}
