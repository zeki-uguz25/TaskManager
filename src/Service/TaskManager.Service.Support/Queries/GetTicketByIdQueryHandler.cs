using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.DTOs;

namespace TaskManager.Service.Support.Queries;

public class GetTicketByIdQuery : IRequest<SupportTicketDto>
{
    public Guid TicketId { get; set; }
    public Guid RequestingUserId { get; set; }
    public bool IsAdminOrModerator { get; set; }

    public GetTicketByIdQuery(Guid ticketId, Guid requestingUserId, bool isAdminOrModerator)
    {
        TicketId = ticketId;
        RequestingUserId = requestingUserId;
        IsAdminOrModerator = isAdminOrModerator;
    }
}

public class GetTicketByIdQueryHandler : IRequestHandler<GetTicketByIdQuery, SupportTicketDto>
{
    private readonly ISupportTicketRepository _ticketRepository;

    public GetTicketByIdQueryHandler(ISupportTicketRepository ticketRepository)
    {
        _ticketRepository = ticketRepository;
    }

    public async Task<SupportTicketDto> Handle(GetTicketByIdQuery request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId);
        (ticket is null).IfTrueThrow(() => new NotFoundException(SharedResource.Support_Ticket_NotFound));

        (!request.IsAdminOrModerator && ticket!.UserId != request.RequestingUserId)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Support_Ticket_NotAuthorized));

        return new SupportTicketDto(
            ticket!.Id, ticket.UserId, ticket.Subject, ticket.Body,
            ticket.Status.ToString(), ticket.Response,
            ticket.CreatedAt, ticket.UpdatedAt
        );
    }
}
