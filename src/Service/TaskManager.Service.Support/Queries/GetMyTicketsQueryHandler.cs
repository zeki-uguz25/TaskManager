using MediatR;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.DTOs;

namespace TaskManager.Service.Support.Queries;

public class GetMyTicketsQuery : IRequest<GetMyTicketsResponse>
{
    public Guid UserId { get; set; }

    public GetMyTicketsQuery(Guid userId)
    {
        UserId = userId;
    }
}

public class GetMyTicketsResponse
{
    public List<SupportTicketDto> Tickets { get; set; }

    public GetMyTicketsResponse(List<SupportTicketDto> tickets)
    {
        Tickets = tickets;
    }
}

public class GetMyTicketsQueryHandler : IRequestHandler<GetMyTicketsQuery, GetMyTicketsResponse>
{
    private readonly ISupportTicketRepository _ticketRepository;

    public GetMyTicketsQueryHandler(ISupportTicketRepository ticketRepository)
    {
        _ticketRepository = ticketRepository;
    }

    public async Task<GetMyTicketsResponse> Handle(GetMyTicketsQuery request, CancellationToken cancellationToken)
    {
        var tickets = await _ticketRepository.GetByUserIdAsync(request.UserId);

        var dtos = tickets.Select(t => new SupportTicketDto(
            t.Id, t.UserId, t.Subject, t.Body,
            t.Status.ToString(), t.Response,
            t.CreatedAt, t.UpdatedAt
        )).ToList();

        return new GetMyTicketsResponse(dtos);
    }
}
