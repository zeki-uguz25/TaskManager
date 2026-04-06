using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.CodeAnalysis.Differencing;
using Microsoft.Extensions.Configuration;
using System.Composition;
using TaskManager.Core.Interfaces;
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
    private readonly ICacheService _cache;
    private readonly TimeSpan _cacheDuration;
    private static readonly SemaphoreSlim _lock = new(1, 1);

    public GetAllTeamsQueryHandler(ITeamRepository teamRepository, ITeamMemberRepository memberRepository, ICacheService cache, IConfiguration configuration)
    {
        _teamRepository = teamRepository;
        _memberRepository = memberRepository;
        _cache = cache;
        var minutes = configuration.GetValue<int>("CacheSettings:AllTeamsDurationMinutes");
        _cacheDuration = TimeSpan.FromMinutes(minutes > 0 ? minutes : 5);
    }

    public async Task<GetAllTeamsResponse> Handle(GetAllTeamsQuery request, CancellationToken cancellationToken)
    {
        // Arama yapılıyorsa cache kullanılmaz
        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var filtered = await _teamRepository.SearchByNameAsync(request.Name);
            return new GetAllTeamsResponse(await BuildDtosAsync(filtered));
        }

        var cached = _cache.Get<IEnumerable<TeamDto>>(CacheKeys.AllTeams);
        if (cached is not null)
            return new GetAllTeamsResponse(cached);

        await _lock.WaitAsync(cancellationToken);

        //Cache Stampede Nedir?
        //Cache’teki bir veri süresi dolunca(expire olunca), aynı anda çok fazla isteğin cache yerine direkt veritabanına yüklenmesi durumudur.
        try
        {
            // Bekleme sırasında başka bir istek cache'i doldurmuş olabilir
            cached = _cache.Get<IEnumerable<TeamDto>>(CacheKeys.AllTeams);
            if (cached is not null)
                return new GetAllTeamsResponse(cached);

            var teams = await _teamRepository.GetAllAsync();
            var dtos = await BuildDtosAsync(teams);

            _cache.Set(CacheKeys.AllTeams, dtos, _cacheDuration);

            return new GetAllTeamsResponse(dtos);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<List<TeamDto>> BuildDtosAsync(IEnumerable<TaskManager.Domain.Entities.Team> teams)
    {
        var dtos = new List<TeamDto>();
        foreach (var team in teams)
        {
            var members = await _memberRepository.GetByTeamIdAsync(team.Id);
            int count = members.Count(m => m.Status == MemberStatus.Active);
            dtos.Add(new TeamDto(team.Id, team.Name, team.Description, team.Code, team.IsActive, count, team.CreatedAt));
        }
        return dtos;
    }
}
