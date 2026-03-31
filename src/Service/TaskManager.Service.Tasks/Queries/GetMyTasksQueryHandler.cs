using MediatR;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.DTOs;

namespace TaskManager.Service.Tasks.Queries;

public class GetMyTasksQuery : IRequest<GetMyTasksResponse>
{
    public Guid UserId { get; set; }

    public GetMyTasksQuery(Guid userId)
    {
        UserId = userId;
    }
}

public class GetMyTasksResponse
{
    public List<TaskDto> Tasks { get; set; }

    public GetMyTasksResponse(List<TaskDto> tasks)
    {
        Tasks = tasks;
    }
}

public class GetMyTasksQueryHandler : IRequestHandler<GetMyTasksQuery, GetMyTasksResponse>
{
    private readonly ITaskRepository _taskRepository;

    public GetMyTasksQueryHandler(ITaskRepository taskRepository)
    {
        _taskRepository = taskRepository;
    }

    public async Task<GetMyTasksResponse> Handle(GetMyTasksQuery request, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetByAssignedUserAsync(request.UserId);

        var dtos = tasks.Select(task => new TaskDto(
            task.Id, task.Title, task.Description, task.TeamId, task.ParentTaskId,
            task.CreatedByUserId, task.Status.ToString(), task.Importance.ToString(),
            task.MaxAssigneeCount, task.Deadline, task.CompletedAt, task.CreatedAt,
            task.Assignments.Select(a => new TaskAssignmentDto(a.UserId, a.Status.ToString(), a.AssignedAt)).ToList(),
            new List<TaskApplicationDto>()
        )).ToList();

        return new GetMyTasksResponse(dtos);
    }
}
