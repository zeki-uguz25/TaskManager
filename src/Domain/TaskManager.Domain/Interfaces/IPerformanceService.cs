using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Interfaces;

public interface IPerformanceService
{
    Task RecordTaskCompletedAsync(Guid userId, Guid teamId, TaskImportance importance, DateTime? deadline, DateTime completedAt, CancellationToken cancellationToken);
    Task RecordTaskRejectedAsync(Guid userId, Guid teamId, CancellationToken cancellationToken);
    Task RecordTaskParticipatedAsync(Guid userId, Guid teamId, TaskImportance importance, CancellationToken cancellationToken);
}
