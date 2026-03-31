using MediatR;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.DTOs;

namespace TaskManager.Service.Teams.Queries;

public class GetAllTeamsQuery : IRequest<GetAllTeamsResponse>
{
    public string? Name { get; set; }

    public GetAllTeamsQuery(string? name)
    {
        Name = name;
    }
}

public class GetAllTeamsResponse
{
    public IEnumerable<TeamDto> Teams { get; set; }

    public GetAllTeamsResponse(IEnumerable<TeamDto> teams)
    {
        Teams = teams;
    }
}

public class GetAllTeamsQueryHandler : IRequestHandler<GetAllTeamsQuery, GetAllTeamsResponse>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMemberRepository _memberRepository;

    public GetAllTeamsQueryHandler(ITeamRepository teamRepository, ITeamMemberRepository memberRepository)
    {
        _teamRepository = teamRepository;
        _memberRepository = memberRepository;
    }

    public async Task<GetAllTeamsResponse> Handle(GetAllTeamsQuery request, CancellationToken cancellationToken)
    {
        var teams = string.IsNullOrWhiteSpace(request.Name)
            ? await _teamRepository.GetAllAsync()
            : await _teamRepository.SearchByNameAsync(request.Name);

        var dtos = new List<TeamDto>();
        foreach (var team in teams)
        {
            var members = await _memberRepository.GetByTeamIdAsync(team.Id);
            int count = members.Count(m => m.Status == MemberStatus.Active);
            dtos.Add(new TeamDto(team.Id, team.Name, team.Description, team.Code, team.IsActive, count, team.CreatedAt));
        }

        return new GetAllTeamsResponse(dtos);
    }
}
