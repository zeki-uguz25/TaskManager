using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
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

// IAsyncLifetime — her testten önce/sonra async işlem yapmak için
public class CreateTaskIntegrationTests : IntegrationTestBase
{
    private CreateTaskCommandHandler BuildHandler()
    {
        // Gerçek repository'ler — gerçek DB'ye bağlı
        var taskRepo = new TaskRepository(DbContext);
        var memberRepo = new TeamMemberRepository(DbContext);
        var teamAccess = new TeamAccessService(memberRepo);

        // Sadece bildirim ve kanal servisleri mock — bunları test etmiyoruz
        var channelCreation = new Mock<IChannelCreationService>();
        var notificationService = new Mock<INotificationService>();
        var unitOfWork = new UnitOfWork(DbContext);

        return new CreateTaskCommandHandler(
            taskRepo,
            teamAccess,
            memberRepo,
            channelCreation.Object,
            notificationService.Object,
            unitOfWork,
            NullLogger<CreateTaskCommandHandler>.Instance);
    }

    // Her testten önce DB'yi temizle
    private async Task Reset() => await ResetDatabaseAsync();

    // Manager olan bir kullanıcı task oluşturduğunda, o task gerçekten PostgreSQL'e kaydediliyor mu?
    [Fact]
    public async Task Handle_WhenValid_TaskSavedToDatabase()
    {
        await Reset();// her testin başında önceki testlerin bıraktığı verileri temizliyoruz.

        // Arrange — gerçek DB'ye kullanıcı, takım ve üyelik ekle
        var user = new User { Id = Guid.NewGuid(), FullName = "Test User", Email = "test@test.com", PasswordHash = "hash" };
        var team = new Team { Id = Guid.NewGuid(), Name = "Test Team", CreatedByUserId = user.Id };
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = team.Id,
            UserId = user.Id,
            Role = Roles.TeamManager,
            Status = MemberStatus.Active
        };

        DbContext.Users.Add(user);
        DbContext.Teams.Add(team);
        DbContext.TeamMembers.Add(member);
        await DbContext.SaveChangesAsync();

        var command = new CreateTaskCommand("Integration Task", null, team.Id, null, user.Id, TaskImportance.Medium, null, null);

        // Act
        var result = await BuildHandler().Handle(command, CancellationToken.None);

        // Assert — DB'den çekip kontrol et
        var savedTask = await DbContext.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == result.Id);
        //Normalde AppDbContext'te HasQueryFilter ile silinen kayıtları getimeyiz. Ama burda IgnoreQueryFilters kullanarak silinmiş kayıtları da getiir diyoruz.
        //bunu beklenmedik bir davranış için yapıyoruz.
        savedTask.Should().NotBeNull();
        savedTask!.Title.Should().Be("Integration Task");
        savedTask.TeamId.Should().Be(team.Id);
        savedTask.Status.Should().Be(TaskStatus.Unassigned);
        savedTask.IsDeleted.Should().BeFalse();
    }

    // Takımda hiç üyeliği olmayan bir kullanıcı task oluşturmaya çalışırsa gerçekten ForbiddenException fırlatılıyor mu?
    [Fact]
    public async Task Handle_WhenNotMember_ThrowsForbiddenException()
    {
        await Reset();

        // Arrange — kullanıcı takımda üye değil
        var user = new User { Id = Guid.NewGuid(), FullName = "Test User", Email = "test2@test.com", PasswordHash = "hash" };
        var team = new Team { Id = Guid.NewGuid(), Name = "Test Team", CreatedByUserId = user.Id };

        DbContext.Users.Add(user);
        DbContext.Teams.Add(team);
        await DbContext.SaveChangesAsync();

        var command = new CreateTaskCommand("Task", null, team.Id, null, user.Id, TaskImportance.Medium, null, null);

        // Act
        var act = () => BuildHandler().Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // Takımda üye olan ama manager rolü olmayan bir kullanıcı task oluşturmaya çalışırsa gerçekten ForbiddenException fırlatılıyor mu?
    [Fact]
    public async Task Handle_WhenNotManager_ThrowsForbiddenException()
    {
        await Reset();

        // Arrange — kullanıcı üye ama manager değil
        var user = new User { Id = Guid.NewGuid(), FullName = "Test User", Email = "test3@test.com", PasswordHash = "hash" };
        var team = new Team { Id = Guid.NewGuid(), Name = "Test Team", CreatedByUserId = user.Id };
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = team.Id,
            UserId = user.Id,
            Role = Roles.TeamMember,   // manager değil
            Status = MemberStatus.Active
        };

        DbContext.Users.Add(user);
        DbContext.Teams.Add(team);
        DbContext.TeamMembers.Add(member);
        await DbContext.SaveChangesAsync();

        var command = new CreateTaskCommand("Task", null, team.Id, null, user.Id, TaskImportance.Medium, null, null);

        // Act
        var act = () => BuildHandler().Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
