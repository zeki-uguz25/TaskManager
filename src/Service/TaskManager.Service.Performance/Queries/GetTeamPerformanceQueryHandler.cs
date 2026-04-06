using MediatR;
using Microsoft.Extensions.Configuration;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Performance.Queries;

public class GetTeamPerformanceQuery : IRequest<GetTeamPerformanceResponse>
{
    public Guid TeamId { get; set; }

    public GetTeamPerformanceQuery(Guid teamId)
    {
        TeamId = teamId;
    }
}

public class UserPerformanceDto
{
    public Guid UserId { get; set; }
    public int CompletedTaskCount { get; set; }
    public int CompletedOnTimeCount { get; set; }
    public int RejectedTaskCount { get; set; }
    public int ParticipatedTaskCount { get; set; }
    public int HighOrCriticalTaskCount { get; set; }

    public UserPerformanceDto(Guid userId, int completedTaskCount, int completedOnTimeCount,
        int rejectedTaskCount, int participatedTaskCount, int highOrCriticalTaskCount)
    {
        UserId = userId;
        CompletedTaskCount = completedTaskCount;
        CompletedOnTimeCount = completedOnTimeCount;
        RejectedTaskCount = rejectedTaskCount;
        ParticipatedTaskCount = participatedTaskCount;
        HighOrCriticalTaskCount = highOrCriticalTaskCount;
    }
}

public class GetTeamPerformanceResponse
{
    public List<UserPerformanceDto> Performances { get; set; }

    public GetTeamPerformanceResponse(List<UserPerformanceDto> performances)
    {
        Performances = performances;
    }
}

public class GetTeamPerformanceQueryHandler : IRequestHandler<GetTeamPerformanceQuery, GetTeamPerformanceResponse>
{
    private readonly IUserTeamPerformanceRepository _performanceRepository;
    private readonly IDistributedCacheService _cache;
    private readonly TimeSpan _cacheDuration;

    public GetTeamPerformanceQueryHandler(IUserTeamPerformanceRepository performanceRepository, IDistributedCacheService cache, IConfiguration configuration)
    {
        _performanceRepository = performanceRepository;
        _cache = cache;
        var minutes = configuration.GetValue<int>("CacheSettings:AllTeamsDurationMinutes");
        _cacheDuration = TimeSpan.FromMinutes(minutes > 0 ? minutes : 5);
    }

    public async Task<GetTeamPerformanceResponse> Handle(GetTeamPerformanceQuery request, CancellationToken cancellationToken)
    {
        var cacheKey = CacheKeys.TeamPerformance(request.TeamId);

        var cached = _cache.Get<GetTeamPerformanceResponse>(cacheKey);
        if (cached is not null)
            return cached;

        var performances = await _performanceRepository.GetByTeamAsync(request.TeamId);

        var dtos = performances.Select(p => new UserPerformanceDto(
            p.UserId,
            p.CompletedTaskCount,
            p.CompletedOnTimeCount,
            p.RejectedTaskCount,
            p.ParticipatedTaskCount,
            p.HighOrCriticalTaskCount
        )).ToList();

        var response = new GetTeamPerformanceResponse(dtos);
        _cache.Set(cacheKey, response, _cacheDuration);

        return response;
    }
}
