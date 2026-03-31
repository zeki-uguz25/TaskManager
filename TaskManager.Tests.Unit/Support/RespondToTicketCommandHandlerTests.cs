using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.Commands;

namespace TaskManager.Tests.Unit.Support;

public class RespondToTicketCommandHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _ticketRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly RespondToTicketCommandHandler _handler;

    public RespondToTicketCommandHandlerTests()
    {
        _handler = new RespondToTicketCommandHandler(_ticketRepo.Object, _notificationService.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTicketNotFound_ThrowsNotFoundException()
    {
        _ticketRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((SupportTicket?)null);

        var act = () => _handler.Handle(new RespondToTicketCommand(Guid.NewGuid(), "response"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenTicketClosed_ThrowsConflictException()
    {
        var ticket = new SupportTicket { Id = Guid.NewGuid(), Status = TicketStatus.Closed };
        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);

        var act = () => _handler.Handle(new RespondToTicketCommand(ticket.Id, "response"), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenValid_UpdatesTicketAndNotifiesUser()
    {
        var userId = Guid.NewGuid();
        var ticket = new SupportTicket { Id = Guid.NewGuid(), UserId = userId, Subject = "Help", Status = TicketStatus.Open };

        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);

        var result = await _handler.Handle(new RespondToTicketCommand(ticket.Id, "Here is the answer"), CancellationToken.None);

        ticket.Response.Should().Be("Here is the answer");
        ticket.Status.Should().Be(TicketStatus.Answered);
        result.Response.Should().Be("Here is the answer");
        _notificationService.Verify(n => n.SendAsync(userId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.SupportTicketResponded, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
