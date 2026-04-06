using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Commands;

public class AssignTaskRequest
{
    public Guid TargetUserId { get; set; }
}

public class AssignTaskCommand : IRequest
{
    public Guid TaskId { get; set; }
    public Guid TargetUserId { get; set; }
    public Guid RequestingUserId { get; set; }

    public AssignTaskCommand(Guid taskId, Guid targetUserId, Guid requestingUserId)
    {
        TaskId = taskId;
        TargetUserId = targetUserId;
        RequestingUserId = requestingUserId;
    }
}

public class AssignTaskCommandHandler : IRequestHandler<AssignTaskCommand>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskAssignmentRepository _assignmentRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly INotificationService _notificationService;
    private readonly IPerformanceService _performanceService;
    private readonly IUnitOfWork _unitOfWork;

    public AssignTaskCommandHandler(ITaskRepository taskRepository, ITaskAssignmentRepository assignmentRepository, ITeamAccessService teamAccess, INotificationService notificationService, IPerformanceService performanceService, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _assignmentRepository = assignmentRepository;
        _teamAccess = teamAccess;
        _notificationService = notificationService;
        _performanceService = performanceService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(AssignTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithDetailsAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        (!(await _teamAccess.IsActiveMemberAsync(task!.TeamId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var requestingRole = await _teamAccess.GetMemberRoleAsync(task.TeamId, request.RequestingUserId);
        var isManager = requestingRole == Roles.TeamManager;
        var isModerator = requestingRole == Roles.TeamModerator;
        var isCreator = task.CreatedByUserId == request.RequestingUserId;

        bool canAssign;
        if (task.ParentTaskId is null)
        {
            canAssign = isManager;
        }
        else
        {
            var isAssignedToTask = await _assignmentRepository.IsAssignedAsync(task.Id, request.RequestingUserId);
            canAssign = isManager || ((isModerator || isCreator) && (isCreator || isAssignedToTask));
        }

        (!canAssign).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotAuthorized));

        (!(await _teamAccess.IsActiveMemberAsync(task.TeamId, request.TargetUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var targetRole = await _teamAccess.GetMemberRoleAsync(task.TeamId, request.TargetUserId);
        var targetIsManager = targetRole == Roles.TeamManager;
        if (targetIsManager && request.TargetUserId != request.RequestingUserId)
            throw new ForbiddenException(SharedResource.Task_CannotAssignManager);

        (await _assignmentRepository.IsAssignedAsync(task.Id, request.TargetUserId))
            .IfTrueThrow(() => new ConflictException(SharedResource.Task_AlreadyAssigned));

        if (task.MaxAssigneeCount.HasValue)
        {
            (task.Assignments.Count >= task.MaxAssigneeCount.Value)
                .IfTrueThrow(() => new ConflictException(SharedResource.Task_MaxAssigneeReached));
        }

        var assignment = new TaskAssignment
        {
            TaskId = task.Id,
            UserId = request.TargetUserId,
            AssignedAt = DateTime.UtcNow,
            Status = AssignmentStatus.InProgress
        };

        await _assignmentRepository.AddAsync(assignment);

        if (task.Status == Domain.Enums.TaskStatus.Unassigned)
        {
            task.Status = Domain.Enums.TaskStatus.InProgress;
            _taskRepository.Update(task);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(
            request.TargetUserId,
            "Task Assigned",
            $"You have been assigned to the task \"{task.Title}\".",
            NotificationType.TaskAssigned,
            cancellationToken);

        await _performanceService.RecordTaskParticipatedAsync(request.TargetUserId, task.TeamId, task.Importance, cancellationToken);
    }
}
