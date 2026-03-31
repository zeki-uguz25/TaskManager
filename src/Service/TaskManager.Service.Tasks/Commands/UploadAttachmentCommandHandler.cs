using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Commands;

public class UploadAttachmentCommand : IRequest<UploadAttachmentResponse>
{
    public Guid TaskId { get; set; }
    public Guid UploadedBy { get; set; }
    public IFormFile File { get; set; } = null!;

    public UploadAttachmentCommand(Guid taskId, Guid uploadedBy, IFormFile file)
    {
        TaskId = taskId;
        UploadedBy = uploadedBy;
        File = file;
    }
}

public class UploadAttachmentResponse
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class UploadAttachmentCommandHandler : IRequestHandler<UploadAttachmentCommand, UploadAttachmentResponse>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskAttachmentRepository _attachmentRepository;
    private readonly ITeamAccessService _teamAccess;
    private readonly IWebHostEnvironment _env;
    private readonly IUnitOfWork _unitOfWork;

    private static readonly string[] AllowedExtensions = [".pdf", ".doc", ".docx", ".xls", ".xlsx", ".png", ".jpg", ".jpeg", ".gif", ".zip", ".txt"];
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    public UploadAttachmentCommandHandler(
        ITaskRepository taskRepository,
        ITaskAttachmentRepository attachmentRepository,
        ITeamAccessService teamAccess,
        IWebHostEnvironment env,
        IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _attachmentRepository = attachmentRepository;
        _teamAccess = teamAccess;
        _env = env;
        _unitOfWork = unitOfWork;
    }

    public async Task<UploadAttachmentResponse> Handle(UploadAttachmentCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        (!(await _teamAccess.IsActiveMemberAsync(task!.TeamId, request.UploadedBy)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        (request.File.Length == 0).IfTrueThrow(() => new ValidationException(SharedResource.Attachment_Empty));
        (request.File.Length > MaxFileSizeBytes).IfTrueThrow(() => new ValidationException(SharedResource.Attachment_TooLarge));

        var extension = Path.GetExtension(request.File.FileName).ToLowerInvariant();
        (!AllowedExtensions.Contains(extension)).IfTrueThrow(() => new ValidationException(SharedResource.Attachment_InvalidType));

        var uploadFolder = Path.Combine(_env.WebRootPath, "uploads", "tasks", request.TaskId.ToString());
        Directory.CreateDirectory(uploadFolder);

        var uniqueFileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(uploadFolder, uniqueFileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
            await request.File.CopyToAsync(stream, cancellationToken);

        var relativePath = Path.Combine("uploads", "tasks", request.TaskId.ToString(), uniqueFileName).Replace("\\", "/");

        var attachment = new TaskAttachment
        {
            TaskId = request.TaskId,
            UploadedBy = request.UploadedBy,
            FileName = request.File.FileName,
            FilePath = relativePath,
            FileSizeBytes = request.File.Length
        };

        await _attachmentRepository.AddAsync(attachment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new UploadAttachmentResponse
        {
            Id = attachment.Id,
            FileName = attachment.FileName,
            FileSizeBytes = attachment.FileSizeBytes,
            UploadedAt = attachment.CreatedAt
        };
    }
}
