using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskManager.App.Db;
using TaskManager.App.Db.Repositories;
using TaskManager.Domain.Entities;
using TaskManager.Service.Notification.Services;
using TaskManager.Service.Support.Commands;
using TicketStatus = TaskManager.Domain.Enums.TicketStatus;


namespace TaskManager.Tests.Integration.Support;

public class CreateTicketCommandHandlerTests : IntegrationTestBase
{
    private CreateTicketCommandHandler BuildHandler()
    {
        var ticketRepo = new SupportTicketRepository(DbContext);
        var unitOfWork = new UnitOfWork(DbContext);
        return new CreateTicketCommandHandler(ticketRepo, unitOfWork);
    }

    private RespondToTicketCommandHandler BuildRespondHandler()
    {
        var ticketRepo = new SupportTicketRepository(DbContext);
        var notificationRepo = new NotificationRepository(DbContext);
        var notificationService = new NotificationService(notificationRepo, new UnitOfWork(DbContext));
        return new RespondToTicketCommandHandler(ticketRepo, notificationService, new UnitOfWork(DbContext));
    }

    private async Task Reset() => await ResetDatabaseAsync();

    [Fact]//Geçerli bir kullanıcı ID'si ve bilgilerle ticket oluştur. Veritabanına kaydedildi mi kontrol et
    public async Task Handle_WhenValid_TicketSavedToDatabase()
    {
        await Reset();
        var user = new User { Id = Guid.NewGuid(), FullName = "Test User", Email = "test@gmail.com", PasswordHash = "hash" };

        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();

        var command = new CreateTicketCommand(user.Id, "Ban", "Ban");

        var result = await BuildHandler().Handle(command, CancellationToken.None);

        var savedSupportTicket = await DbContext.SupportTickets.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == result.Id);
        //t → veritabanındaki her bir satırı temsil ediyor (EF Core tabloyu tararken her kaydı t olarak geçiyor)
        //result.Id → handler'ın döndürdüğü SupportTicketDto'nun ID'si

        savedSupportTicket.Should().NotBeNull();

    }

    [Fact]//xUnit'e "bu bir test metodudur, çalıştır" demek.
    public async Task Handle_WhenValid_ReturnsCorrectDto()// handler'ın döndürdüğü sonucun doğru olup olmadığını kontrol eder:
    {
        await Reset();

        var user = new User { Id = Guid.NewGuid(), FullName = "Test User", Email = "test@gmail.com", PasswordHash = "hash" };

        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();

        var command = new CreateTicketCommand (user.Id, "Ban", "Ban");

        var result = await BuildHandler().Handle(command, CancellationToken.None);

        var savedSupportTicket=await DbContext.SupportTickets.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == result.Id);

        savedSupportTicket.Should().NotBeNull();    
        savedSupportTicket.UserId.Should().Be(user.Id);
        savedSupportTicket.Subject.Should().Be("Ban");
        savedSupportTicket.Body.Should().Be("Ban");
        savedSupportTicket.Status.Should().Be(TicketStatus.Open);

    }

    [Fact]//Bir moderatör veya admin, açık olan bir ticket'a yanıt verdiğinde:
          //Ticket'ın status'u Answered oluyor mu
          //Ticket'ın Response alanı girilen yanıtla dolmuş mu
    public async Task Handle_WhenValid_TicketStatusChangedToAnswered()
    {
        await Reset();

        // 1. Kullanıcı oluştur
        var ticketCreator = new User { Id = Guid.NewGuid(), FullName = "User", Email = "user@gmail.com", PasswordHash = "hash" };
        DbContext.Users.Add(ticketCreator);
        await DbContext.SaveChangesAsync();

        // 2. Ticket oluştur
        var createCommand = new CreateTicketCommand(ticketCreator.Id, "Ban", "Ban");
        var ticketResult = await BuildHandler().Handle(createCommand, CancellationToken.None);

        // 3. Ticket'a yanıt ver
        var respondHandler = BuildRespondHandler();


        var respondCommand = new RespondToTicketCommand(ticketResult.Id, "Çözüldü");
        await respondHandler.Handle(respondCommand, CancellationToken.None);

        // 4. Kontrol et
        var savedTicket = await DbContext.SupportTickets.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == ticketResult.Id);

        savedTicket.Should().NotBeNull();
        savedTicket!.Status.Should().Be(TicketStatus.Answered);
        savedTicket.Response.Should().Be("Çözüldü");
    }
}