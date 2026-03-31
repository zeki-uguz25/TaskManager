using MediatR;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.DTOs;

namespace TaskManager.Service.Teams.Queries;

public class GetMyInvitesQuery : IRequest<GetMyInvitesResponse>
{
    public Guid UserId { get; set; }

    public GetMyInvitesQuery(Guid userId)
    {
        UserId = userId;
    }
}

public class GetMyInvitesResponse
{
    public IEnumerable<InviteDto> Invites { get; set; }

    public GetMyInvitesResponse(IEnumerable<InviteDto> invites)
    {
        Invites = invites;
    }
}

public class GetMyInvitesQueryHandler : IRequestHandler<GetMyInvitesQuery, GetMyInvitesResponse>
{
    private readonly ITeamJoinRequestRepository _joinRequestRepository;

    public GetMyInvitesQueryHandler(ITeamJoinRequestRepository joinRequestRepository)
    {
        _joinRequestRepository = joinRequestRepository;
    }

    public async Task<GetMyInvitesResponse> Handle(GetMyInvitesQuery request, CancellationToken cancellationToken)
    {
        var invites = await _joinRequestRepository.GetPendingInvitesByUserIdAsync(request.UserId);

        var dtos = invites.Select(i => new InviteDto(
            i.Id,
            i.TeamId,
            i.Team.Name,
            i.InvitedByUserId!.Value,
            i.CreatedAt
        ));

        return new GetMyInvitesResponse(dtos);
    }
}
