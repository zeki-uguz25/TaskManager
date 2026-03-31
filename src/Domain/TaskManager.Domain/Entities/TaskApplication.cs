using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class TaskApplication : AuditableEntity
{
    public Guid TaskId { get; set; }
    public Guid UserId { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
    public string? Note { get; set; }

    public TaskItem Task { get; set; } = null!;
}
