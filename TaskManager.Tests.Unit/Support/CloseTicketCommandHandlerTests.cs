using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.Commands;

namespace TaskManager.Tests.Unit.Support;

public class CloseTicketCommandHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _ticketRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly CloseTicketCommandHandler _handler;

    public CloseTicketCommandHandlerTests()
    {
        _handler = new CloseTicketCommandHandler(_ticketRepo.Object, _userRoleRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTicketNotFound_ThrowsNotFoundException()
    {
        _ticketRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((SupportTicket?)null);

        var act = () => _handler.Handle(new CloseTicketCommand(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyClosed_ThrowsConflictException()
    {
        var ticket = new SupportTicket { Id = Guid.NewGuid(), Status = TicketStatus.Closed };
        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);

        var act = () => _handler.Handle(new CloseTicketCommand(ticket.Id, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenNotOwnerAndNotAdmin_ThrowsForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();
        var ticket = new SupportTicket { Id = Guid.NewGuid(), UserId = ownerId, Status = TicketStatus.Open };

        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(requesterId)).ReturnsAsync(new List<string> { "Member" });

        var act = () => _handler.Handle(new CloseTicketCommand(ticket.Id, requesterId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenOwner_ClosesTicket()
    {
        var ownerId = Guid.NewGuid();
        var ticket = new SupportTicket { Id = Guid.NewGuid(), UserId = ownerId, Status = TicketStatus.Open };

        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);

        await _handler.Handle(new CloseTicketCommand(ticket.Id, ownerId), CancellationToken.None);

        ticket.Status.Should().Be(TicketStatus.Closed);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAdmin_ClosesAnyTicket()
    {
        var adminId = Guid.NewGuid();
        var ticket = new SupportTicket { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), Status = TicketStatus.Open };

        _ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });

        await _handler.Handle(new CloseTicketCommand(ticket.Id, adminId), CancellationToken.None);

        ticket.Status.Should().Be(TicketStatus.Closed);
    }
}
