using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Commands;

public class DeleteTaskCommand : IRequest
{
    public Guid TaskId { get; set; }
    public Guid RequestingUserId { get; set; }

    public DeleteTaskCommand(Guid taskId, Guid requestingUserId)
    {
        TaskId = taskId;
        RequestingUserId = requestingUserId;
    }
}

public class DeleteTaskCommandHandler : IRequestHandler<DeleteTaskCommand>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteTaskCommandHandler(ITaskRepository taskRepository, ITeamAccessService teamAccess, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _teamAccess = teamAccess;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithDetailsAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        (!(await _teamAccess.IsManagerAsync(task!.TeamId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Task_ManagerOnly));

        var assigneeIds = task.Assignments
            .Select(a => a.UserId)
            .Distinct()
            .ToList();

        _taskRepository.SoftDelete(task);

        foreach (var sub in task.SubTasks)
            _taskRepository.SoftDelete(sub);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var userId in assigneeIds)
        {
            await _notificationService.SendAsync(
                userId,
                "Task Deleted",
                $"The task \"{task.Title}\" has been deleted.",
                NotificationType.TaskDeleted,
                cancellationToken);
        }
    }
}
