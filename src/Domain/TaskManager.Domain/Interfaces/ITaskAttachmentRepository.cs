using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface ITaskAttachmentRepository
{
    Task<TaskAttachment?> GetByIdAsync(Guid id);
    Task<IEnumerable<TaskAttachment>> GetByTaskIdAsync(Guid taskId);
    Task AddAsync(TaskAttachment attachment);
    void SoftDelete(TaskAttachment attachment);
}
