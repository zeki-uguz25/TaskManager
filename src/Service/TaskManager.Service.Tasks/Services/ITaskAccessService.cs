namespace TaskManager.Service.Tasks.Services;

public interface ITaskAccessService
{
    Task<bool> IsAssignedAsync(Guid taskId, Guid userId);
}
