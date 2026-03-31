using TaskManager.Core.Entity;

namespace TaskManager.Domain.Entities;

public class Vote : Entity
{
    public Guid UserId { get; set; }
    public Guid VotingSessionId { get; set; }
    public bool VoteChoice { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ManagerVote VotingSession { get; set; } = null!;
}
