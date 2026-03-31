using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaskManager.App.Db;
using TaskManager.App.Db.Repositories;
using TaskManager.Domain.Entities;
using TaskManager.Service.Notification.Services;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Integration.Tasks
{
    public class AssignTaskCommandHandlerTests : IntegrationTestBase
    {
        private AssignTaskCommandHandler BuildHandler()
        {
            var taskRepo = new TaskRepository(DbContext);
            var assignmentRepo= new TaskAssignmentRepository(DbContext);
            var memberRepo = new TeamMemberRepository(DbContext);
            var teamAccessService = new TeamAccessService(memberRepo);
            var notificationRepo = new NotificationRepository(DbContext);
            var notificationService = new NotificationService(notificationRepo, new UnitOfWork(DbContext));
            return new AssignTaskCommandHandler(taskRepo,assignmentRepo,teamAccessService,notificationService,new UnitOfWork(DbContext));
        }
        private async Task Reset() => await ResetDatabaseAsync();

        [Fact]//bir task oluştur, kullanıcıya ata, atandı mı kontrol et
        public async Task Handle_WhenManagerAssignsTask_AssignmentSavedToDatabase()
        {
            await Reset();

            var user = new User { Id = Guid.NewGuid(), FullName = "Test User", Email = "test@gmail.com", PasswordHash = "hash" };
            var adminUser = new User { Id = Guid.NewGuid(), FullName = "Test User2", Email = "test2@gmail.com", PasswordHash = "hash" };
            var team= new 
            var task = new TaskItem
            {
                Title = "Test Task",
                TeamId = team.Id,
                CreatedByUserId = adminUser.Id
            };

        }
    }
}
