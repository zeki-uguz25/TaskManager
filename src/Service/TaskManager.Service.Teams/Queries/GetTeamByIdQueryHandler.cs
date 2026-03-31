using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Service.Teams.DTOs;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Teams.Queries;

public class GetTeamByIdQuery : IRequest<GetTeamByIdResponse>
{
    public Guid TeamId { get; set; }
    public Guid RequestingUserId { get; set; }

    public GetTeamByIdQuery(Guid teamId, Guid requestingUserId)
    {
        TeamId = teamId;
        RequestingUserId = requestingUserId;
    }
}

public class GetTeamByIdResponse
{
    public TeamDetailDto Team { get; set; }

    public GetTeamByIdResponse(TeamDetailDto team)
    {
        Team = team;
    }
}

public class GetTeamByIdQueryHandler : IRequestHandler<GetTeamByIdQuery, GetTeamByIdResponse>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly IUserLookupService _userLookup;

    public GetTeamByIdQueryHandler(ITeamRepository teamRepository, ITeamMemberRepository memberRepository, IUserLookupService userLookup)
    {
        _teamRepository = teamRepository;
        _memberRepository = memberRepository;
        _userLookup = userLookup;
    }

    public async Task<GetTeamByIdResponse> Handle(GetTeamByIdQuery request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(request.TeamId);
        (team is null).IfTrueThrow(() => new NotFoundException(SharedResource.Team_NotFound));

        (!(await _memberRepository.IsMemberAsync(request.TeamId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var members = (await _memberRepository.GetByTeamIdAsync(request.TeamId)).ToList();
        var memberDtos = new List<TeamMemberDto>();

        foreach (var m in members)
        {
            var user = await _userLookup.GetUserInfoAsync(m.UserId);
            if (user is not null)
                memberDtos.Add(new TeamMemberDto(m.UserId, user.FullName, user.Email, m.Role, m.JoinedAt));
        }

        var dto = new TeamDetailDto(team!.Id, team.Name, team.Description, team.Code, team.IsActive, team.CreatedAt, memberDtos);
        return new GetTeamByIdResponse(dto);
    }
}
