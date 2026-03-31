using TaskManager.Core.Entity;

namespace TaskManager.Domain.Entities;

public class TaskAttachment : SoftDeletableEntity
{
    public Guid TaskId { get; set; }
    public Guid UploadedBy { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }

    public TaskItem Task { get; set; } = null!;
}
