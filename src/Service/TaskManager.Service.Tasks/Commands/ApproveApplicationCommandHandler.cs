using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Commands;

public class ApproveApplicationCommand : IRequest
{
    public Guid ApplicationId { get; set; }
    public Guid RequestingUserId { get; set; }
    public bool IsApproved { get; set; }

    public ApproveApplicationCommand(Guid applicationId, Guid requestingUserId, bool isApproved)
    {
        ApplicationId = applicationId;
        RequestingUserId = requestingUserId;
        IsApproved = isApproved;
    }
}

public class ApproveApplicationCommandHandler : IRequestHandler<ApproveApplicationCommand>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskApplicationRepository _applicationRepository;
    private readonly ITaskAssignmentRepository _assignmentRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly INotificationService _notificationService;
    private readonly IPerformanceService _performanceService;
    private readonly IUnitOfWork _unitOfWork;

    public ApproveApplicationCommandHandler(ITaskRepository taskRepository, ITaskApplicationRepository applicationRepository, ITaskAssignmentRepository assignmentRepository, ITeamAccessService teamAccess, INotificationService notificationService, IPerformanceService performanceService, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _applicationRepository = applicationRepository;
        _assignmentRepository = assignmentRepository;
        _teamAccess = teamAccess;
        _notificationService = notificationService;
        _performanceService = performanceService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ApproveApplicationCommand request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetByIdAsync(request.ApplicationId);
        (application is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_Application_NotFound));
        (application!.Status != ApplicationStatus.Pending)
            .IfTrueThrow(() => new ConflictException(SharedResource.Task_Application_AlreadyProcessed));

        var task = await _taskRepository.GetByIdWithDetailsAsync(application.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        (!(await _teamAccess.IsActiveMemberAsync(task!.TeamId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var role = await _teamAccess.GetMemberRoleAsync(task.TeamId, request.RequestingUserId);
        var isManager = role == Roles.TeamManager;
        var isModerator = role == Roles.TeamModerator;
        var isCreator = task.CreatedByUserId == request.RequestingUserId;
        var isAssignedToTask = await _assignmentRepository.IsAssignedAsync(task.Id, request.RequestingUserId);

        bool canApprove = task.ParentTaskId is null
            ? isManager
            : isManager || ((isModerator || isCreator) && (isCreator || isAssignedToTask));

        (!canApprove).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotAuthorized));

        if (!request.IsApproved)
        {
            application.Status = ApplicationStatus.Rejected;
            _applicationRepository.Update(application);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.SendAsync(
                application.UserId,
                "Görev Başvurusu Reddedildi",
                $"'{task.Title}' görevine başvurunuz reddedildi.",
                NotificationType.TaskApplicationRejected,
                cancellationToken);
            return;
        }

        if (task.MaxAssigneeCount.HasValue)
        {
            (task.Assignments.Count >= task.MaxAssigneeCount.Value)
                .IfTrueThrow(() => new ConflictException(SharedResource.Task_MaxAssigneeReached));
        }

        application.Status = ApplicationStatus.Approved;
        _applicationRepository.Update(application);

        var assignment = new TaskAssignment
        {
            TaskId = task.Id,
            UserId = application.UserId,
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
            application.UserId,
            "Görev Başvurusu Onaylandı",
            $"'{task.Title}' görevine başvurunuz onaylandı.",
            NotificationType.TaskApplicationApproved,
            cancellationToken);

        await _performanceService.RecordTaskParticipatedAsync(application.UserId, task.TeamId, task.Importance, cancellationToken);
    }
}
