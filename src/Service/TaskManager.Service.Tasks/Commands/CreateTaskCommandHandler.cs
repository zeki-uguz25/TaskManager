using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Resources;
using TaskManager.Service.Tasks.Services;
using TaskManager.Service.Teams.Services;
using NotificationType = TaskManager.Domain.Enums.NotificationType;

namespace TaskManager.Service.Tasks.Commands;

public class CreateTaskRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid TeamId { get; set; }
    public Guid? ParentTaskId { get; set; }
    public TaskImportance? Importance { get; set; }
    public int? MaxAssigneeCount { get; set; }
    public DateTime? Deadline { get; set; }
}

public class CreateTaskCommand : IRequest<CreateTaskResponse>
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid TeamId { get; set; }
    public Guid? ParentTaskId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public TaskImportance? Importance { get; set; }
    public int? MaxAssigneeCount { get; set; }
    public DateTime? Deadline { get; set; }

    public CreateTaskCommand(string title, string? description, Guid teamId, Guid? parentTaskId, Guid createdByUserId, TaskImportance? importance, int? maxAssigneeCount, DateTime? deadline)
    {
        Title = title;
        Description = description;
        TeamId = teamId;
        ParentTaskId = parentTaskId;
        CreatedByUserId = createdByUserId;
        Importance = importance;
        MaxAssigneeCount = maxAssigneeCount;
        Deadline = deadline;
    }
}

public class CreateTaskResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public CreateTaskResponse(Guid id, string title, string status, DateTime createdAt)
    {
        Id = id;
        Title = title;
        Status = status;
        CreatedAt = createdAt;
    }
}

public class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage(_ => ValidationMessages.Title_Required)
            .MaximumLength(200).WithMessage(_ => ValidationMessages.Title_MaxLength);

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage(_ => ValidationMessages.Description_MaxLength);

        RuleFor(x => x.MaxAssigneeCount)
            .GreaterThan(0).WithMessage(_ => ValidationMessages.MaxAssigneeCount_GreaterThanZero)
            .When(x => x.MaxAssigneeCount.HasValue);
    }
}

public class CreateTaskCommandHandler : IRequestHandler<CreateTaskCommand, CreateTaskResponse>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly IChannelCreationService _channelCreation;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateTaskCommandHandler> _logger;

    public CreateTaskCommandHandler(ITaskRepository taskRepository, ITeamAccessService teamAccess, ITeamMemberRepository memberRepository, IChannelCreationService channelCreation, INotificationService notificationService, IUnitOfWork unitOfWork, ILogger<CreateTaskCommandHandler> logger)
    {
        _taskRepository = taskRepository;
        _teamAccess = teamAccess;
        _memberRepository = memberRepository;
        _channelCreation = channelCreation;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<CreateTaskResponse> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        (!(await _teamAccess.IsActiveMemberAsync(request.TeamId, request.CreatedByUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var isManager = await _teamAccess.IsManagerAsync(request.TeamId, request.CreatedByUserId);

        if (request.ParentTaskId is null)
        {
            (!isManager).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_ManagerOnlyCreateMain));
        }
        else
        {
            var parentTask = await _taskRepository.GetByIdAsync(request.ParentTaskId.Value);
            (parentTask is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));
            (parentTask!.TeamId != request.TeamId).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotFound));
            (parentTask.ParentTaskId is not null).IfTrueThrow(() => new ConflictException(SharedResource.Task_NoSubTaskUnderSubTask));

            var role = await _teamAccess.GetMemberRoleAsync(request.TeamId, request.CreatedByUserId);
            var isModerator = role == Roles.TeamModerator;
            (!isManager && !isModerator).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_ManagerOrModeratorOnly));
        }

        var task = new TaskItem
        {
            Title = request.Title,
            Description = request.Description,
            TeamId = request.TeamId,
            ParentTaskId = request.ParentTaskId,
            CreatedByUserId = request.CreatedByUserId,
            Importance = request.Importance ?? TaskImportance.Medium,
            MaxAssigneeCount = request.MaxAssigneeCount,
            Deadline = request.Deadline,
            Status = Domain.Enums.TaskStatus.Unassigned
        };

        await _taskRepository.AddAsync(task);
        await _channelCreation.CreateTaskChannelAsync(task.Id, request.CreatedByUserId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Task created. TaskId: {TaskId}, Title: {Title}, TeamId: {TeamId}, CreatedByUserId: {CreatedByUserId}",
            task.Id, task.Title, task.TeamId, task.CreatedByUserId);

        if (task.Importance == TaskImportance.Critical)
        {
            var allMembers = await _memberRepository.GetByTeamIdAsync(task.TeamId);
            foreach (var member in allMembers)
            {
                await _notificationService.SendAsync(
                    member.UserId,
                    "Critical Task Created",
                    $"A new critical task \"{task.Title}\" has been created in your team.",
                    NotificationType.CriticalTaskCreated,
                    cancellationToken);
            }
        }

        return new CreateTaskResponse(task.Id, task.Title, task.Status.ToString(), task.CreatedAt);
    }
}
