using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Commands;

public class ApplyForTaskRequest
{
    public string? Note { get; set; }
}

public class ApplyForTaskCommand : IRequest
{
    public Guid TaskId { get; set; }
    public Guid UserId { get; set; }
    public string? Note { get; set; }

    public ApplyForTaskCommand(Guid taskId, Guid userId, string? note)
    {
        TaskId = taskId;
        UserId = userId;
        Note = note;
    }
}

public class ApplyForTaskCommandHandler : IRequestHandler<ApplyForTaskCommand>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskApplicationRepository _applicationRepository;
    private readonly ITaskAssignmentRepository _assignmentRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public ApplyForTaskCommandHandler(ITaskRepository taskRepository, ITaskApplicationRepository applicationRepository, ITaskAssignmentRepository assignmentRepository, ITeamAccessService teamAccess, ITeamMemberRepository memberRepository, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _applicationRepository = applicationRepository;
        _assignmentRepository = assignmentRepository;
        _teamAccess = teamAccess;
        _memberRepository = memberRepository;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ApplyForTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithDetailsAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        (!(await _teamAccess.IsActiveMemberAsync(task!.TeamId, request.UserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        (await _assignmentRepository.IsAssignedAsync(task.Id, request.UserId))
            .IfTrueThrow(() => new ConflictException(SharedResource.Task_AlreadyAssigned));

        (await _applicationRepository.GetPendingAsync(task.Id, request.UserId) is not null)
            .IfTrueThrow(() => new ConflictException(SharedResource.Task_AlreadyApplied));

        if (task.MaxAssigneeCount.HasValue)
        {
            (task.Assignments.Count >= task.MaxAssigneeCount.Value)
                .IfTrueThrow(() => new ConflictException(SharedResource.Task_MaxAssigneeReached));
        }

        var role = await _teamAccess.GetMemberRoleAsync(task.TeamId, request.UserId);

        if (role == Roles.TeamManager)
        {
            var assignment = new TaskAssignment
            {
                TaskId = task.Id,
                UserId = request.UserId,
                AssignedAt = DateTime.UtcNow,
                Status = AssignmentStatus.InProgress
            };
            await _assignmentRepository.AddAsync(assignment);

            if (task.Status == Domain.Enums.TaskStatus.Unassigned)
            {
                task.Status = Domain.Enums.TaskStatus.InProgress;
                _taskRepository.Update(task);
            }
        }
        else
        {
            var application = new TaskApplication
            {
                TaskId = task.Id,
                UserId = request.UserId,
                Note = request.Note,
                Status = ApplicationStatus.Pending
            };
            await _applicationRepository.AddAsync(application);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var managers = await _memberRepository.GetManagersByTeamIdAsync(task.TeamId);
            foreach (var manager in managers)
            {
                await _notificationService.SendAsync(
                    manager.UserId,
                    "New Task Application",
                    $"A new application has been submitted for the task \"{task.Title}\".",
                    NotificationType.TaskApplicationReceived,
                    cancellationToken);
            }
            return;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
