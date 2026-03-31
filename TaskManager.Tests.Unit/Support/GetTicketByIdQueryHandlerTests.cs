using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.Queries;

namespace TaskManager.Tests.Unit.Support;

public class GetTicketByIdQueryHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _ticketRepo = new();
    private readonly GetTicketByIdQueryHandler _handler;

    public GetTicketByIdQueryHandlerTests()
    {
        _handler = new GetTicketByIdQueryHandler(_ticketRepo.Object);
    }

    [Fact]
    public async Task Handle_WhenNotFound_ThrowsNotFoundException()
    {
        _ticketRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((SupportTicket?)null);

        var act = () => _handler.Handle(new GetTicketByIdQuery(Guid.NewGuid(), Guid.NewGuid(), false), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotOwnerAndNotAdmin_ThrowsForbiddenException()
    {
        var ticket = new SupportTicket { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), Status = TicketStatus.Open };
        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);

        var act = () => _handler.Handle(new GetTicketByIdQuery(ticket.Id, Guid.NewGuid(), false), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenOwner_ReturnsTicket()
    {
        var ownerId = Guid.NewGuid();
        var ticket = new SupportTicket { Id = Guid.NewGuid(), UserId = ownerId, Subject = "Issue", Status = TicketStatus.Open };
        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);

        var result = await _handler.Handle(new GetTicketByIdQuery(ticket.Id, ownerId, false), CancellationToken.None);

        result.Subject.Should().Be("Issue");
    }

    [Fact]
    public async Task Handle_WhenAdmin_ReturnsAnyTicket()
    {
        var ticket = new SupportTicket { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), Subject = "Issue", Status = TicketStatus.Open };
        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);

        var result = await _handler.Handle(new GetTicketByIdQuery(ticket.Id, Guid.NewGuid(), true), CancellationToken.None);

        result.Subject.Should().Be("Issue");
    }
}
