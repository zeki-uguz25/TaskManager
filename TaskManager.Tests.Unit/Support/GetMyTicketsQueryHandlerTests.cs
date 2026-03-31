using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.Queries;

namespace TaskManager.Tests.Unit.Support;

public class GetMyTicketsQueryHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _ticketRepo = new();
    private readonly GetMyTicketsQueryHandler _handler;

    public GetMyTicketsQueryHandlerTests()
    {
        _handler = new GetMyTicketsQueryHandler(_ticketRepo.Object);
    }

    [Fact]
    public async Task Handle_ReturnsTicketsForUser()
    {
        var userId = Guid.NewGuid();
        _ticketRepo.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(new List<SupportTicket>
        {
            new() { Id = Guid.NewGuid(), UserId = userId, Subject = "S1", Status = TicketStatus.Open },
            new() { Id = Guid.NewGuid(), UserId = userId, Subject = "S2", Status = TicketStatus.Closed }
        });

        var result = await _handler.Handle(new GetMyTicketsQuery(userId), CancellationToken.None);

        result.Tickets.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_WhenNoTickets_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        _ticketRepo.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(new List<SupportTicket>());

        var result = await _handler.Handle(new GetMyTicketsQuery(userId), CancellationToken.None);

        result.Tickets.Should().BeEmpty();
    }
}
