using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Commands;

public class ChangeTaskStatusRequest
{
    public string Action { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
}

public class ChangeTaskStatusCommand : IRequest
{
    public Guid TaskId { get; set; }
    public Guid RequestingUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }

    public ChangeTaskStatusCommand(Guid taskId, Guid requestingUserId, string action, string? rejectionReason)
    {
        TaskId = taskId;
        RequestingUserId = requestingUserId;
        Action = action;
        RejectionReason = rejectionReason;
    }
}

public class ChangeTaskStatusCommandHandler : IRequestHandler<ChangeTaskStatusCommand>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskAssignmentRepository _assignmentRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly INotificationService _notificationService;
    private readonly IPerformanceService _performanceService;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeTaskStatusCommandHandler(ITaskRepository taskRepository, ITaskAssignmentRepository assignmentRepository, ITeamAccessService teamAccess, INotificationService notificationService, IPerformanceService performanceService, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _assignmentRepository = assignmentRepository;
        _teamAccess = teamAccess;
        _notificationService = notificationService;
        _performanceService = performanceService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ChangeTaskStatusCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithDetailsAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        (!(await _teamAccess.IsActiveMemberAsync(task!.TeamId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var role = await _teamAccess.GetMemberRoleAsync(task.TeamId, request.RequestingUserId);
        var isManager = role == Roles.TeamManager;
        var isModerator = role == Roles.TeamModerator;
        var isCreator = task.CreatedByUserId == request.RequestingUserId;
        var isAssignedToTask = await _assignmentRepository.IsAssignedAsync(task.Id, request.RequestingUserId);

        bool notifyRejected = false;

        switch (request.Action.ToLower())
        {
            case "approve":
            {
                bool canApprove = task.ParentTaskId is null
                    ? isManager || isCreator
                    : isManager || ((isModerator || isCreator) && (isCreator || isAssignedToTask));

                (!canApprove).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotAuthorized));
                (task.Status != Domain.Enums.TaskStatus.AwaitingManagerApproval &&
                 task.Status != Domain.Enums.TaskStatus.AwaitingModeratorApproval)
                    .IfTrueThrow(() => new ConflictException(SharedResource.Task_NotInReview));

                task.Status = Domain.Enums.TaskStatus.Completed;
                task.CompletedAt = DateTime.UtcNow;
                break;
            }
            case "reject":
            {
                bool canReject = task.ParentTaskId is null
                    ? isManager || isCreator
                    : isManager || ((isModerator || isCreator) && (isCreator || isAssignedToTask));

                (!canReject).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotAuthorized));
                (task.Status != Domain.Enums.TaskStatus.AwaitingManagerApproval &&
                 task.Status != Domain.Enums.TaskStatus.AwaitingModeratorApproval)
                    .IfTrueThrow(() => new ConflictException(SharedResource.Task_NotInReview));

                task.Status = Domain.Enums.TaskStatus.Rejected;
                task.RejectionReason = request.RejectionReason;
                notifyRejected = true;
                break;
            }
            case "passive":
            {
                (!(isManager || isCreator)).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotAuthorized));
                task.Status = Domain.Enums.TaskStatus.Passive;
                break;
            }
            case "reopen":
            {
                (!(isManager || isCreator)).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotAuthorized));
                (task.Status != Domain.Enums.TaskStatus.Rejected && task.Status != Domain.Enums.TaskStatus.Passive)
                    .IfTrueThrow(() => new ConflictException(SharedResource.Task_CannotReopen));
                task.Status = Domain.Enums.TaskStatus.InProgress;
                task.RejectionReason = null;
                break;
            }
            default:
                throw new ValidationException(SharedResource.Task_InvalidAction);
        }

        _taskRepository.Update(task);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (notifyRejected)
        {
            var assigneeIds = task.Assignments.Select(a => a.UserId).Distinct().ToList();
            foreach (var userId in assigneeIds)
            {
                await _notificationService.SendAsync(
                    userId,
                    "Task Rejected",
                    $"The task \"{task.Title}\" has been rejected. Reason: {request.RejectionReason}",
                    NotificationType.TaskRejected,
                    cancellationToken);

                await _performanceService.RecordTaskRejectedAsync(userId, task.TeamId, cancellationToken);
            }
        }
        else if (task.Status == Domain.Enums.TaskStatus.Completed)
        {
            var assigneeIds = task.Assignments.Select(a => a.UserId).Distinct().ToList();
            foreach (var userId in assigneeIds)
            {
                await _performanceService.RecordTaskCompletedAsync(
                    userId, task.TeamId, task.Importance, task.Deadline, task.CompletedAt!.Value, cancellationToken);
            }
        }
    }
}
