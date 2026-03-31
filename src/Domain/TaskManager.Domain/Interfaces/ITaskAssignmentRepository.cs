using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface ITaskAssignmentRepository
{
    Task<TaskAssignment?> GetAsync(Guid taskId, Guid userId);
    Task<IEnumerable<TaskAssignment>> GetByTaskIdAsync(Guid taskId);
    Task AddAsync(TaskAssignment assignment);
    void Update(TaskAssignment assignment);
    void Remove(TaskAssignment assignment);
    Task<bool> IsAssignedAsync(Guid taskId, Guid userId);
}
