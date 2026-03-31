using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class TaskItem : SoftDeletableEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid TeamId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid? ParentTaskId { get; set; }
    public Enums.TaskStatus Status { get; set; } = Enums.TaskStatus.Unassigned;
    public TaskImportance Importance { get; set; } = TaskImportance.Medium;
    public int? MaxAssigneeCount { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? RejectionReason { get; set; }

    public TaskItem? ParentTask { get; set; }
    public ICollection<TaskItem> SubTasks { get; set; } = [];
    public ICollection<TaskAssignment> Assignments { get; set; } = [];
    public ICollection<TaskApplication> Applications { get; set; } = [];
    public ICollection<TaskAttachment> Attachments { get; set; } = [];
}
