using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface ITaskApplicationRepository
{
    Task<TaskApplication?> GetByIdAsync(Guid id);
    Task<TaskApplication?> GetPendingAsync(Guid taskId, Guid userId);
    Task<IEnumerable<TaskApplication>> GetByTaskIdAsync(Guid taskId);
    Task AddAsync(TaskApplication application);
    void Update(TaskApplication application);
}
