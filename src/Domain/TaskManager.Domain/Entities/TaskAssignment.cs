using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class TaskAssignment : AuditableEntity
{
    public Guid TaskId { get; set; }
    public Guid UserId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public AssignmentStatus Status { get; set; } = AssignmentStatus.InProgress;

    public TaskItem Task { get; set; } = null!;
}
