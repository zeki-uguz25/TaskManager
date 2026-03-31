using MediatR;
using Microsoft.AspNetCore.Hosting;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Commands;

public class DeleteAttachmentCommand : IRequest
{
    public Guid AttachmentId { get; set; }
    public Guid RequestingUserId { get; set; }

    public DeleteAttachmentCommand(Guid attachmentId, Guid requestingUserId)
    {
        AttachmentId = attachmentId;
        RequestingUserId = requestingUserId;
    }
}

public class DeleteAttachmentCommandHandler : IRequestHandler<DeleteAttachmentCommand>
{
    private readonly ITaskAttachmentRepository _attachmentRepository;
    private readonly ITaskRepository _taskRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly IWebHostEnvironment _env;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteAttachmentCommandHandler(
        ITaskAttachmentRepository attachmentRepository,
        ITaskRepository taskRepository,
        ITeamAccessService teamAccess,
        IWebHostEnvironment env,
        IUnitOfWork unitOfWork)
    {
        _attachmentRepository = attachmentRepository;
        _taskRepository = taskRepository;
        _teamAccess = teamAccess;
        _env = env;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteAttachmentCommand request, CancellationToken cancellationToken)
    {
        var attachment = await _attachmentRepository.GetByIdAsync(request.AttachmentId);
        (attachment is null).IfTrueThrow(() => new NotFoundException(SharedResource.Attachment_NotFound));

        var task = await _taskRepository.GetByIdAsync(attachment!.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        var isManager = await _teamAccess.IsManagerAsync(task!.TeamId, request.RequestingUserId);
        var isUploader = attachment.UploadedBy == request.RequestingUserId;
        (!isManager && !isUploader).IfTrueThrow(() => new ForbiddenException(SharedResource.Attachment_NotAuthorized));

        var fullPath = Path.Combine(_env.WebRootPath, attachment.FilePath.Replace("/", Path.DirectorySeparatorChar.ToString()));
        if (File.Exists(fullPath))
            File.Delete(fullPath);

        _attachmentRepository.SoftDelete(attachment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
