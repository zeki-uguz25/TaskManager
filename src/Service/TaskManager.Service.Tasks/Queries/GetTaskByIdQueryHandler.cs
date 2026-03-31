using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.DTOs;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Queries;

public class GetTaskByIdQuery : IRequest<GetTaskByIdResponse>
{
    public Guid TaskId { get; set; }
    public Guid RequestingUserId { get; set; }

    public GetTaskByIdQuery(Guid taskId, Guid requestingUserId)
    {
        TaskId = taskId;
        RequestingUserId = requestingUserId;
    }
}

public class GetTaskByIdResponse
{
    public TaskDto Task { get; set; }

    public GetTaskByIdResponse(TaskDto task)
    {
        Task = task;
    }
}

public class GetTaskByIdQueryHandler : IRequestHandler<GetTaskByIdQuery, GetTaskByIdResponse>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITeamAccessService _teamAccess;

    public GetTaskByIdQueryHandler(ITaskRepository taskRepository, ITeamAccessService teamAccess)
    {
        _taskRepository = taskRepository;
        _teamAccess = teamAccess;
    }

    public async Task<GetTaskByIdResponse> Handle(GetTaskByIdQuery request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithDetailsAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        (!(await _teamAccess.IsActiveMemberAsync(task!.TeamId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var isManagerOrModerator = await _teamAccess.IsManagerAsync(task!.TeamId, request.RequestingUserId);
        if (!isManagerOrModerator)
        {
            var role = await _teamAccess.GetMemberRoleAsync(task.TeamId, request.RequestingUserId);
            isManagerOrModerator = role == Domain.Enums.Roles.TeamModerator;
        }

        var assignmentDtos = task.Assignments
            .Select(a => new TaskAssignmentDto(a.UserId, a.Status.ToString(), a.AssignedAt))
            .ToList();

        var applicationDtos = isManagerOrModerator
            ? task.Applications
                .Select(a => new TaskApplicationDto(a.Id, a.UserId, a.Status.ToString(), a.Note, a.CreatedAt))
                .ToList()
            : new List<TaskApplicationDto>();

        var dto = new TaskDto(
            task.Id, task.Title, task.Description, task.TeamId, task.ParentTaskId,
            task.CreatedByUserId, task.Status.ToString(), task.Importance.ToString(),
            task.MaxAssigneeCount, task.Deadline, task.CompletedAt, task.CreatedAt,
            assignmentDtos, applicationDtos
        );

        return new GetTaskByIdResponse(dto);
    }
}
