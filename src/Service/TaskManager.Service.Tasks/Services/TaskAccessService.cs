using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Tasks.Services;

public class TaskAccessService : ITaskAccessService
{
    private readonly ITaskAssignmentRepository _assignmentRepository;

    public TaskAccessService(ITaskAssignmentRepository assignmentRepository)
    {
        _assignmentRepository = assignmentRepository;
    }

    public async Task<bool> IsAssignedAsync(Guid taskId, Guid userId)
    {
        return await _assignmentRepository.IsAssignedAsync(taskId, userId);
    }
}
