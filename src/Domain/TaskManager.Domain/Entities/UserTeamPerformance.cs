using TaskManager.Core.Entity;

namespace TaskManager.Domain.Entities;

public class UserTeamPerformance : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid TeamId { get; set; }

    public int CompletedTaskCount { get; set; }
    public int CompletedOnTimeCount { get; set; }
    public int RejectedTaskCount { get; set; }
    public int ParticipatedTaskCount { get; set; }
    public int HighOrCriticalTaskCount { get; set; }
}
