using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Performance.Services;

public class PerformanceService : IPerformanceService
{
    private readonly IUserTeamPerformanceRepository _performanceRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDistributedCacheService _cache;

    public PerformanceService(IUserTeamPerformanceRepository performanceRepository, IUnitOfWork unitOfWork, IDistributedCacheService cache)
    {
        _performanceRepository = performanceRepository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task RecordTaskCompletedAsync(Guid userId, Guid teamId, TaskImportance importance, DateTime? deadline, DateTime completedAt, CancellationToken cancellationToken)
    {
        var (perf, isNew) = await GetOrCreateAsync(userId, teamId);

        perf.CompletedTaskCount++;

        if (deadline.HasValue && completedAt <= deadline.Value)
            perf.CompletedOnTimeCount++;

        if (importance == TaskImportance.High || importance == TaskImportance.Critical)
            perf.HighOrCriticalTaskCount++;

        if (!isNew) _performanceRepository.Update(perf);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _cache.Remove(CacheKeys.TeamPerformance(teamId));
    }

    public async Task RecordTaskRejectedAsync(Guid userId, Guid teamId, CancellationToken cancellationToken)
    {
        var (perf, isNew) = await GetOrCreateAsync(userId, teamId);
        perf.RejectedTaskCount++;
        if (!isNew) _performanceRepository.Update(perf);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _cache.Remove(CacheKeys.TeamPerformance(teamId));
    }

    public async Task RecordTaskParticipatedAsync(Guid userId, Guid teamId, TaskImportance importance, CancellationToken cancellationToken)
    {
        var (perf, isNew) = await GetOrCreateAsync(userId, teamId);
        perf.ParticipatedTaskCount++;

        if (importance == TaskImportance.High || importance == TaskImportance.Critical)
            perf.HighOrCriticalTaskCount++;

        if (!isNew) _performanceRepository.Update(perf);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _cache.Remove(CacheKeys.TeamPerformance(teamId));
    }

    private async Task<(UserTeamPerformance perf, bool isNew)> GetOrCreateAsync(Guid userId, Guid teamId)
    {
        var perf = await _performanceRepository.GetAsync(userId, teamId);
        if (perf is not null)
            return (perf, false);

        perf = new UserTeamPerformance { UserId = userId, TeamId = teamId };
        await _performanceRepository.AddAsync(perf);
        return (perf, true);
    }
}
