using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Tasks.Commands;

public class ChangeAssignmentStatusRequest
{
    public string Status { get; set; } = string.Empty; // "done", "passive", "reopen"
}

public class ChangeAssignmentStatusCommand : IRequest
{
    public Guid TaskId { get; set; }
    public Guid RequestingUserId { get; set; }
    public string Status { get; set; } = string.Empty;

    public ChangeAssignmentStatusCommand(Guid taskId, Guid requestingUserId, string status)
    {
        TaskId = taskId;
        RequestingUserId = requestingUserId;
        Status = status;
    }
}

public class ChangeAssignmentStatusCommandHandler : IRequestHandler<ChangeAssignmentStatusCommand>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskAssignmentRepository _assignmentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeAssignmentStatusCommandHandler(ITaskRepository taskRepository, ITaskAssignmentRepository assignmentRepository, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _assignmentRepository = assignmentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ChangeAssignmentStatusCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithDetailsAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        var assignment = await _assignmentRepository.GetAsync(request.TaskId, request.RequestingUserId);
        (assignment is null).IfTrueThrow(() => new ForbiddenException(SharedResource.Task_NotAssigned));

        switch (request.Status.ToLower())
        {
            case "done":
                assignment!.Status = AssignmentStatus.Done;
                _assignmentRepository.Update(assignment);

                // Tüm çalışanlar "bitti" olarak işaretlediyse görev "InReview" olur
                var allAssignments = await _assignmentRepository.GetByTaskIdAsync(task!.Id);
                var activeAssignments = allAssignments.Where(a => a.Status != AssignmentStatus.Passive).ToList();
                var allDone = activeAssignments.All(a => a.Status == AssignmentStatus.Done);

                if (allDone && activeAssignments.Any())
                {
                    // Ana görev için direkt yönetici onayı, alt görev için moderatör onayı
                    task!.Status = task.ParentTaskId is null
                        ? Domain.Enums.TaskStatus.AwaitingManagerApproval
                        : Domain.Enums.TaskStatus.AwaitingModeratorApproval;
                    _taskRepository.Update(task);
                }
                break;

            case "passive":
                assignment!.Status = AssignmentStatus.Passive;
                _assignmentRepository.Update(assignment);
                break;

            case "reopen":
                assignment!.Status = AssignmentStatus.InProgress;
                _assignmentRepository.Update(assignment);

                if (task!.Status == Domain.Enums.TaskStatus.AwaitingManagerApproval ||
                    task.Status == Domain.Enums.TaskStatus.AwaitingModeratorApproval)
                {
                    task.Status = Domain.Enums.TaskStatus.InProgress;
                    _taskRepository.Update(task);
                }
                break;

            default:
                throw new ValidationException(SharedResource.Task_InvalidAction);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
