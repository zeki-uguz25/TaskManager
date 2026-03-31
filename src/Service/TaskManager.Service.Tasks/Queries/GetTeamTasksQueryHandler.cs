using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.DTOs;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Queries;

public class GetTeamTasksQuery : IRequest<GetTeamTasksResponse>
{
    public Guid TeamId { get; set; }
    public Guid RequestingUserId { get; set; }

    public GetTeamTasksQuery(Guid teamId, Guid requestingUserId)
    {
        TeamId = teamId;
        RequestingUserId = requestingUserId;
    }
}

public class GetTeamTasksResponse
{
    public List<TaskDto> Tasks { get; set; }

    public GetTeamTasksResponse(List<TaskDto> tasks)
    {
        Tasks = tasks;
    }
}

public class GetTeamTasksQueryHandler : IRequestHandler<GetTeamTasksQuery, GetTeamTasksResponse>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITeamAccessService _teamAccess;

    public GetTeamTasksQueryHandler(ITaskRepository taskRepository, ITeamAccessService teamAccess)
    {
        _taskRepository = taskRepository;
        _teamAccess = teamAccess;
    }

    public async Task<GetTeamTasksResponse> Handle(GetTeamTasksQuery request, CancellationToken cancellationToken)
    {
        (!(await _teamAccess.IsActiveMemberAsync(request.TeamId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var tasks = await _taskRepository.GetByTeamIdAsync(request.TeamId);

        var dtos = tasks.Select(task => new TaskDto(
            task.Id, task.Title, task.Description, task.TeamId, task.ParentTaskId,
            task.CreatedByUserId, task.Status.ToString(), task.Importance.ToString(),
            task.MaxAssigneeCount, task.Deadline, task.CompletedAt, task.CreatedAt,
            task.Assignments.Select(a => new TaskAssignmentDto(a.UserId, a.Status.ToString(), a.AssignedAt)).ToList(),
            new List<TaskApplicationDto>()
        )).ToList();

        return new GetTeamTasksResponse(dtos);
    }
}
