using TaskManager.Core.Entity;

namespace TaskManager.Domain.Entities;

public class Team : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid CreatedByUserId { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<TeamMember> Members { get; set; } = [];
    public ICollection<ManagerVote> ManagerVotes { get; set; } = [];
    public ICollection<TeamJoinRequest> JoinRequests { get; set; } = [];
}
