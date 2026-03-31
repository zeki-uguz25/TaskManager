using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class ManagerVote : AuditableEntity
{
    public Guid TeamId { get; set; }
    public Guid TargetManagerId { get; set; }
    public Guid InitiatorManagerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public VoteStatus Status { get; set; } = VoteStatus.InProgress;
    public bool? Result { get; set; }
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(1);

    public Team Team { get; set; } = null!;
    public ICollection<Vote> Votes { get; set; } = [];
}
