using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(Guid id);
    Task<TaskItem?> GetByIdWithDetailsAsync(Guid id);
    Task<IEnumerable<TaskItem>> GetByTeamIdAsync(Guid teamId);
    Task<IEnumerable<TaskItem>> GetByAssignedUserAsync(Guid userId);
    Task AddAsync(TaskItem task);
    void Update(TaskItem task);
    void SoftDelete(TaskItem task);
}
