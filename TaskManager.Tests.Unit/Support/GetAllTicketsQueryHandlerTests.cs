using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.Queries;

namespace TaskManager.Tests.Unit.Support;

public class GetAllTicketsQueryHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _ticketRepo = new();
    private readonly GetAllTicketsQueryHandler _handler;

    public GetAllTicketsQueryHandlerTests()
    {
        _handler = new GetAllTicketsQueryHandler(_ticketRepo.Object);
    }

    [Fact]
    public async Task Handle_WhenNoFilter_ReturnsAllTickets()
    {
        _ticketRepo.Setup(r => r.GetAllAsync(null)).ReturnsAsync(new List<SupportTicket>
        {
            new() { Id = Guid.NewGuid(), Subject = "T1", Status = TicketStatus.Open },
            new() { Id = Guid.NewGuid(), Subject = "T2", Status = TicketStatus.Closed }
        });

        var result = await _handler.Handle(new GetAllTicketsQuery(null), CancellationToken.None);

        result.Tickets.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_WhenStatusFilter_PassesFilterToRepository()
    {
        _ticketRepo.Setup(r => r.GetAllAsync(TicketStatus.Open)).ReturnsAsync(new List<SupportTicket>
        {
            new() { Id = Guid.NewGuid(), Subject = "T1", Status = TicketStatus.Open }
        });

        var result = await _handler.Handle(new GetAllTicketsQuery("Open"), CancellationToken.None);

        result.Tickets.Should().HaveCount(1);
        _ticketRepo.Verify(r => r.GetAllAsync(TicketStatus.Open), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenInvalidStatus_PassesNullToRepository()
    {
        _ticketRepo.Setup(r => r.GetAllAsync(null)).ReturnsAsync(new List<SupportTicket>());

        await _handler.Handle(new GetAllTicketsQuery("invalid-status"), CancellationToken.None);

        _ticketRepo.Verify(r => r.GetAllAsync(null), Times.Once);
    }
}
