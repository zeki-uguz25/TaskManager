using MediatR;
using TaskManager.Domain.Enums;
using TaskManager.Service.Teams.DTOs;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Queries;

public class GetMyTeamsQuery : IRequest<GetMyTeamsResponse>
{
    public Guid UserId { get; set; }

    public GetMyTeamsQuery(Guid userId)
    {
        UserId = userId;
    }
}

public class GetMyTeamsResponse
{
    public IEnumerable<TeamDto> Teams { get; set; }

    public GetMyTeamsResponse(IEnumerable<TeamDto> teams)
    {
        Teams = teams;
    }
}

public class GetMyTeamsQueryHandler : IRequestHandler<GetMyTeamsQuery, GetMyTeamsResponse>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMemberRepository _memberRepository;

    public GetMyTeamsQueryHandler(ITeamRepository teamRepository, ITeamMemberRepository memberRepository)
    {
        _teamRepository = teamRepository;
        _memberRepository = memberRepository;
    }

    public async Task<GetMyTeamsResponse> Handle(GetMyTeamsQuery request, CancellationToken cancellationToken)
    {
        var teams = await _teamRepository.GetTeamsByUserIdAsync(request.UserId);
        var dtos = new List<TeamDto>();

        foreach (var team in teams)
        {
            var members = await _memberRepository.GetByTeamIdAsync(team.Id);
            int count = members.Count(m => m.Status == MemberStatus.Active);
            dtos.Add(new TeamDto(team.Id, team.Name, team.Description, team.Code, team.IsActive, count, team.CreatedAt));
        }

        return new GetMyTeamsResponse(dtos);
    }
}
