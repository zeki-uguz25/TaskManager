using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.DTOs;

namespace TaskManager.Service.Teams.Queries;

public class GetPendingJoinRequestsQuery : IRequest<GetPendingJoinRequestsResponse>
{
    public Guid TeamId { get; set; }
    public Guid RequestingUserId { get; set; }

    public GetPendingJoinRequestsQuery(Guid teamId, Guid requestingUserId)
    {
        TeamId = teamId;
        RequestingUserId = requestingUserId;
    }
}

public class GetPendingJoinRequestsResponse
{
    public IEnumerable<JoinRequestDto> Requests { get; set; }

    public GetPendingJoinRequestsResponse(IEnumerable<JoinRequestDto> requests)
    {
        Requests = requests;
    }
}

public class GetPendingJoinRequestsQueryHandler : IRequestHandler<GetPendingJoinRequestsQuery, GetPendingJoinRequestsResponse>
{
    private readonly ITeamJoinRequestRepository _joinRequestRepository;
    private readonly ITeamMemberRepository _memberRepository;

    public GetPendingJoinRequestsQueryHandler(ITeamJoinRequestRepository joinRequestRepository, ITeamMemberRepository memberRepository)
    {
        _joinRequestRepository = joinRequestRepository;
        _memberRepository = memberRepository;
    }

    public async Task<GetPendingJoinRequestsResponse> Handle(GetPendingJoinRequestsQuery request, CancellationToken cancellationToken)
    {
        var requester = await _memberRepository.GetAsync(request.TeamId, request.RequestingUserId);
        (requester is null || requester.Status != MemberStatus.Active)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        bool isManager = requester!.Role == Roles.TeamManager;
        bool isModerator = requester.Role == Roles.TeamModerator;

        (!isManager && !isModerator)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotAuthorized));

        var requests = await _joinRequestRepository.GetPendingByTeamIdAsync(request.TeamId);
        var dtos = requests.Select(r => new JoinRequestDto(r.Id, r.UserId, r.Status.ToString(), r.CreatedAt));

        return new GetPendingJoinRequestsResponse(dtos);
    }
}
