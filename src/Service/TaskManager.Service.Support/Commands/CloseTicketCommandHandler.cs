using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Support.Commands;

public class CloseTicketCommand : IRequest
{
    public Guid TicketId { get; set; }
    public Guid RequestingUserId { get; set; }

    public CloseTicketCommand(Guid ticketId, Guid requestingUserId)
    {
        TicketId = ticketId;
        RequestingUserId = requestingUserId;
    }
}

public class CloseTicketCommandHandler : IRequestHandler<CloseTicketCommand>
{
    private readonly ISupportTicketRepository _ticketRepository;
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CloseTicketCommandHandler(ISupportTicketRepository ticketRepository, IUserRoleRepository userRoleRepository, IUnitOfWork unitOfWork)
    {
        _ticketRepository = ticketRepository;
        _userRoleRepository = userRoleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CloseTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId);
        (ticket is null).IfTrueThrow(() => new NotFoundException(SharedResource.Support_Ticket_NotFound));

        (ticket!.Status == TicketStatus.Closed)
            .IfTrueThrow(() => new ConflictException(SharedResource.Support_Ticket_AlreadyClosed));

        var isSelf = ticket.UserId == request.RequestingUserId;
        if (!isSelf)
        {
            var roles = await _userRoleRepository.GetRoleCodesForUserAsync(request.RequestingUserId);
            var isAdminOrModerator = roles.Contains(Roles.Admin.ToString()) || roles.Contains(Roles.SystemModerator.ToString());
            (!isAdminOrModerator).IfTrueThrow(() => new ForbiddenException(SharedResource.Support_Ticket_NotAuthorized));
        }

        ticket.Status = TicketStatus.Closed;

        _ticketRepository.Update(ticket);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
