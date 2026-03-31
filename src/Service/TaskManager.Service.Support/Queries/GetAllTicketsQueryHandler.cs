using MediatR;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.DTOs;

namespace TaskManager.Service.Support.Queries;

public class GetAllTicketsQuery : IRequest<GetAllTicketsResponse>
{
    public string? Status { get; set; }

    public GetAllTicketsQuery(string? status)
    {
        Status = status;
    }
}

public class GetAllTicketsResponse
{
    public List<SupportTicketDto> Tickets { get; set; }

    public GetAllTicketsResponse(List<SupportTicketDto> tickets)
    {
        Tickets = tickets;
    }
}

public class GetAllTicketsQueryHandler : IRequestHandler<GetAllTicketsQuery, GetAllTicketsResponse>
{
    private readonly ISupportTicketRepository _ticketRepository;

    public GetAllTicketsQueryHandler(ISupportTicketRepository ticketRepository)
    {
        _ticketRepository = ticketRepository;
    }

    public async Task<GetAllTicketsResponse> Handle(GetAllTicketsQuery request, CancellationToken cancellationToken)
    {
        TicketStatus? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status) && Enum.TryParse<TicketStatus>(request.Status, true, out var parsed))
            status = parsed;

        var tickets = await _ticketRepository.GetAllAsync(status);

        var dtos = tickets.Select(t => new SupportTicketDto(
            t.Id, t.UserId, t.Subject, t.Body,
            t.Status.ToString(), t.Response,
            t.CreatedAt, t.UpdatedAt
        )).ToList();

        return new GetAllTicketsResponse(dtos);
    }
}
