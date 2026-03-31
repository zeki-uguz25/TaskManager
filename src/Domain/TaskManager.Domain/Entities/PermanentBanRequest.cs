using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class PermanentBanRequest : AuditableEntity
{
    public Guid TargetUserId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public string? Reason { get; set; }
    public PermanentBanRequestStatus Status { get; set; } = PermanentBanRequestStatus.Pending;
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public User TargetUser { get; set; } = null!;
}
