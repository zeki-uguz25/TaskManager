using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using TaskManager.App.Db;
using TaskManager.App.Db.Repositories;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Core.Exception;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;
using TaskStatus = TaskManager.Domain.Enums.TaskStatus;

namespace TaskManager.Tests.Integration.Tasks;

public class DeleteTaskIntegrationTests : IntegrationTestBase
{
    private DeleteTaskCommandHandler BuildHandler()
    {
        var taskRepo = new TaskRepository(DbContext);
        var memberRepo = new TeamMemberRepository(DbContext);
        var teamAccess = new TeamAccessService(memberRepo);
        var notificationService = new Mock<INotificationService>();
        var unitOfWork = new UnitOfWork(DbContext);

        return new DeleteTaskCommandHandler(
            taskRepo,
            teamAccess,
            notificationService.Object,
            unitOfWork);
    }

    private async Task Reset() => await ResetDatabaseAsync();

    [Fact]
    public async Task Handle_WhenValid_TaskIsMarkedAsDeleted()
    {
        await Reset();

        // Arrange — kullanıcı, takım, üyelik ve task DB'ye ekle
        var user = new User { Id = Guid.NewGuid(), FullName = "Manager", Email = "manager@test.com", PasswordHash = "hash" };
        var team = new Team { Id = Guid.NewGuid(), Name = "Team", CreatedByUserId = user.Id };
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = team.Id,
            UserId = user.Id,
            Role = Roles.TeamManager,
            Status = MemberStatus.Active
        };
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Task to Delete",
            TeamId = team.Id,
            CreatedByUserId = user.Id,
            Status = TaskStatus.Unassigned
        };

        DbContext.Users.Add(user);
        DbContext.Teams.Add(team);
        DbContext.TeamMembers.Add(member);
        DbContext.Tasks.Add(task);
        await DbContext.SaveChangesAsync();

        var command = new DeleteTaskCommand(task.Id, user.Id);

        // Act
        await BuildHandler().Handle(command, CancellationToken.None);

        // Assert — IgnoreQueryFilters ile soft delete filtresini aşıp DB'den kontrol et
        var deletedTask = await DbContext.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == task.Id);
        deletedTask.Should().NotBeNull();
        deletedTask!.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenHasSubTasks_SubTasksAlsoDeleted()
    {
        await Reset();

        // Arrange
        var user = new User { Id = Guid.NewGuid(), FullName = "Manager", Email = "manager2@test.com", PasswordHash = "hash" };
        var team = new Team { Id = Guid.NewGuid(), Name = "Team", CreatedByUserId = user.Id };
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = team.Id,
            UserId = user.Id,
            Role = Roles.TeamManager,
            Status = MemberStatus.Active
        };
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Parent Task",
            TeamId = team.Id,
            CreatedByUserId = user.Id,
            Status = TaskStatus.Unassigned
        };
        var sub1 = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Sub Task 1",
            TeamId = team.Id,
            CreatedByUserId = user.Id,
            ParentTaskId = task.Id,
            Status = TaskStatus.Unassigned
        };
        var sub2 = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Sub Task 2",
            TeamId = team.Id,
            CreatedByUserId = user.Id,
            ParentTaskId = task.Id,
            Status = TaskStatus.Unassigned
        };

        DbContext.Users.Add(user);
        DbContext.Teams.Add(team);
        DbContext.TeamMembers.Add(member);
        DbContext.Tasks.AddRange(task, sub1, sub2);
        await DbContext.SaveChangesAsync();

        var command = new DeleteTaskCommand(task.Id, user.Id);

        // Act
        await BuildHandler().Handle(command, CancellationToken.None);

        // Assert — ana task ve her iki sub task da silinmiş olmalı
        var allTasks = await DbContext.Tasks.IgnoreQueryFilters()
            .Where(t => t.Id == task.Id || t.Id == sub1.Id || t.Id == sub2.Id)
            .ToListAsync();

        allTasks.Should().AllSatisfy(t => t.IsDeleted.Should().BeTrue());
    }

    [Fact]
    public async Task Handle_WhenNotManager_ThrowsForbiddenException()
    {
        await Reset();

        // Arrange — kullanıcı üye ama manager değil
        var user = new User { Id = Guid.NewGuid(), FullName = "Member", Email = "member@test.com", PasswordHash = "hash" };
        var team = new Team { Id = Guid.NewGuid(), Name = "Team", CreatedByUserId = user.Id };
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = team.Id,
            UserId = user.Id,
            Role = Roles.TeamMember,
            Status = MemberStatus.Active
        };
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Task",
            TeamId = team.Id,
            CreatedByUserId = user.Id,
            Status = TaskStatus.Unassigned
        };

        DbContext.Users.Add(user);
        DbContext.Teams.Add(team);
        DbContext.TeamMembers.Add(member);
        DbContext.Tasks.Add(task);
        await DbContext.SaveChangesAsync();

        var command = new DeleteTaskCommand(task.Id, user.Id);

        // Act
        var act = () => BuildHandler().Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
