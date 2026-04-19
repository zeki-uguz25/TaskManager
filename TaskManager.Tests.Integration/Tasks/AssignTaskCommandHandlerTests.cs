using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using TaskManager.App.Db;
using TaskManager.App.Db.Repositories;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Service.Notification.Services;
using TaskManager.Service.Performance.Services;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Integration.Tasks;

public class AssignTaskCommandHandlerTests : IntegrationTestBase
{
    private AssignTaskCommandHandler BuildHandler()
    {
        var taskRepo = new TaskRepository(DbContext);
        var assignmentRepo = new TaskAssignmentRepository(DbContext);
        var memberRepo = new TeamMemberRepository(DbContext);
        var teamAccess = new TeamAccessService(memberRepo);
        var notificationRepo = new NotificationRepository(DbContext);
        var notificationService = new NotificationService(notificationRepo, new UnitOfWork(DbContext));
        var performanceRepo = new UserTeamPerformanceRepository(DbContext);
        var performanceService = new PerformanceService(performanceRepo, new UnitOfWork(DbContext), new Mock<IDistributedCacheService>().Object);
        return new AssignTaskCommandHandler(taskRepo, assignmentRepo, teamAccess, notificationService, performanceService, new UnitOfWork(DbContext));
    }

    private async Task Reset() => await ResetDatabaseAsync();

    [Fact]
    public async Task Handle_WhenManagerAssignsTask_AssignmentSavedToDatabase()
    {
        await Reset();

        // 1. Kullanıcılar oluştur
        var manager = new User { Id = Guid.NewGuid(), FullName = "Manager", Email = "manager@gmail.com", PasswordHash = "hash" };
        var member = new User { Id = Guid.NewGuid(), FullName = "Member", Email = "member@gmail.com", PasswordHash = "hash" };
        DbContext.Users.AddRange(manager, member);

        // 2. Ekip oluştur
        var team = new Team { Id = Guid.NewGuid(), Name = "Test Team", Code = "TEST1" };
        DbContext.Teams.Add(team);

        // 3. Manager'ı ekibe yönetici olarak ekle
        DbContext.TeamMembers.Add(new TeamMember
        {
            UserId = manager.Id,
            TeamId = team.Id,
            Role = Roles.TeamManager,
            Status = MemberStatus.Active
        });

        // 4. Member'ı ekibe üye olarak ekle
        DbContext.TeamMembers.Add(new TeamMember
        {
            UserId = member.Id,
            TeamId = team.Id,
            Role = Roles.TeamMember,
            Status = MemberStatus.Active
        });

        // 5. Task oluştur
        var task = new TaskItem
        {
            Title = "Test Task",
            TeamId = team.Id,
            CreatedByUserId = manager.Id
        };
        DbContext.Tasks.Add(task);

        await DbContext.SaveChangesAsync();

        // 6. AssignTask command'ı çalıştır
        var command = new AssignTaskCommand(task.Id, member.Id, manager.Id);
        await BuildHandler().Handle(command, CancellationToken.None);

        // 7. Kontrol et
        var assignment = await DbContext.TaskAssignments.FirstOrDefaultAsync(a => a.TaskId == task.Id && a.UserId == member.Id);

        assignment.Should().NotBeNull();
        assignment!.UserId.Should().Be(member.Id);
        assignment!.TaskId.Should().Be(task.Id);
    }
}
