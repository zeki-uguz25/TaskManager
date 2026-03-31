using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class TeamJoinRequest : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid TeamId { get; set; }
    public JoinRequestStatus Status { get; set; } = JoinRequestStatus.Pending;
    public Guid? ModeratorApprovedBy { get; set; }
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(7);
    public bool IsInvite { get; set; } = false;
    public Guid? InvitedByUserId { get; set; }

    public Team Team { get; set; } = null!;
}
