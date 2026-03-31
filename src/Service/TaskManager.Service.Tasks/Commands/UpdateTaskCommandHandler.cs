using FluentValidation;
using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Resources;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Commands;

public class UpdateTaskRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public TaskImportance? Importance { get; set; }
    public int? MaxAssigneeCount { get; set; }
    public DateTime? Deadline { get; set; }
}

public class UpdateTaskCommand : IRequest
{
    public Guid TaskId { get; set; }
    public Guid RequestingUserId { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public TaskImportance? Importance { get; set; }
    public int? MaxAssigneeCount { get; set; }
    public DateTime? Deadline { get; set; }

    public UpdateTaskCommand(Guid taskId, Guid requestingUserId, string? title, string? description, TaskImportance? importance, int? maxAssigneeCount, DateTime? deadline)
    {
        TaskId = taskId;
        RequestingUserId = requestingUserId;
        Title = title;
        Description = description;
        Importance = importance;
        MaxAssigneeCount = maxAssigneeCount;
        Deadline = deadline;
    }
}

public class UpdateTaskCommandValidator : AbstractValidator<UpdateTaskCommand>
{
    public UpdateTaskCommandValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(200).WithMessage(_ => ValidationMessages.Title_MaxLength)
            .When(x => x.Title is not null);

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage(_ => ValidationMessages.Description_MaxLength)
            .When(x => x.Description is not null);

        RuleFor(x => x.MaxAssigneeCount)
            .GreaterThan(0).WithMessage(_ => ValidationMessages.MaxAssigneeCount_GreaterThanZero)
            .When(x => x.MaxAssigneeCount.HasValue);
    }
}

public class UpdateTaskCommandHandler : IRequestHandler<UpdateTaskCommand>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateTaskCommandHandler(ITaskRepository taskRepository, ITeamAccessService teamAccess, ITeamMemberRepository memberRepository, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _teamAccess = teamAccess;
        _memberRepository = memberRepository;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithDetailsAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        var isManager = await _teamAccess.IsManagerAsync(task!.TeamId, request.RequestingUserId);
        var isCreator = task.CreatedByUserId == request.RequestingUserId;
        (!isManager && !isCreator).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotAuthorized));

        bool becameCritical = request.Importance.HasValue
            && request.Importance.Value == TaskImportance.Critical
            && task.Importance != TaskImportance.Critical;

        if (request.Title is not null) task.Title = request.Title;
        if (request.Description is not null) task.Description = request.Description;
        if (request.Importance.HasValue) task.Importance = request.Importance.Value;
        if (request.MaxAssigneeCount.HasValue) task.MaxAssigneeCount = request.MaxAssigneeCount.Value;
        if (request.Deadline.HasValue) task.Deadline = request.Deadline.Value;

        _taskRepository.Update(task);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var assigneeIds = task.Assignments
            .Select(a => a.UserId)
            .Distinct()
            .ToList();

        foreach (var userId in assigneeIds)
        {
            await _notificationService.SendAsync(
                userId,
                "Task Updated",
                $"The task \"{task.Title}\" has been updated.",
                NotificationType.TaskUpdated,
                cancellationToken);
        }

        if (becameCritical)
        {
            var allMembers = await _memberRepository.GetByTeamIdAsync(task.TeamId);
            foreach (var member in allMembers)
            {
                await _notificationService.SendAsync(
                    member.UserId,
                    "Critical Task Updated",
                    $"The task \"{task.Title}\" has been marked as critical.",
                    NotificationType.TaskUpdated,
                    cancellationToken);
            }
        }
    }
}
