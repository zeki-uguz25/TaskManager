using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.Commands;

namespace TaskManager.Tests.Unit.Support;

public class CreateTicketCommandHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _ticketRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly CreateTicketCommandHandler _handler;

    public CreateTicketCommandHandlerTests()
    {
        _handler = new CreateTicketCommandHandler(_ticketRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenValid_CreatesTicketAndReturnsDto()
    {
        var userId = Guid.NewGuid();
        var cmd = new CreateTicketCommand(userId, "Help needed", "I have an issue");

        var result = await _handler.Handle(cmd, CancellationToken.None);

        result.Subject.Should().Be("Help needed");
        result.Body.Should().Be("I have an issue");
        result.Status.Should().Be(TicketStatus.Open.ToString());
        _ticketRepo.Verify(r => r.AddAsync(It.IsAny<SupportTicket>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
