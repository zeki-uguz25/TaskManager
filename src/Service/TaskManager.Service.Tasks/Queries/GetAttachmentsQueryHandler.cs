using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Service.Tasks.Queries;

public class AttachmentDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public Guid UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class GetAttachmentsQuery : IRequest<List<AttachmentDto>>
{
    public Guid TaskId { get; set; }
    public Guid RequestingUserId { get; set; }

    public GetAttachmentsQuery(Guid taskId, Guid requestingUserId)
    {
        TaskId = taskId;
        RequestingUserId = requestingUserId;
    }
}

public class GetAttachmentsQueryHandler : IRequestHandler<GetAttachmentsQuery, List<AttachmentDto>>
{
    private readonly ITaskAttachmentRepository _attachmentRepository;
    private readonly ITaskRepository _taskRepository;
    private readonly ITeamAccessService _teamAccess;

    public GetAttachmentsQueryHandler(
        ITaskAttachmentRepository attachmentRepository,
        ITaskRepository taskRepository,
        ITeamAccessService teamAccess)
    {
        _attachmentRepository = attachmentRepository;
        _taskRepository = taskRepository;
        _teamAccess = teamAccess;
    }

    public async Task<List<AttachmentDto>> Handle(GetAttachmentsQuery request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(request.TaskId);
        (task is null).IfTrueThrow(() => new NotFoundException(SharedResource.Task_NotFound));

        (!(await _teamAccess.IsActiveMemberAsync(task!.TeamId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var attachments = await _attachmentRepository.GetByTaskIdAsync(request.TaskId);

        return attachments.Select(a => new AttachmentDto
        {
            Id = a.Id,
            FileName = a.FileName,
            FileUrl = $"/{a.FilePath}",
            FileSizeBytes = a.FileSizeBytes,
            UploadedBy = a.UploadedBy,
            UploadedAt = a.CreatedAt
        }).ToList();
    }
}
