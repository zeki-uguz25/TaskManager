using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class TeamMember : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid TeamId { get; set; }
    public Roles Role { get; set; } = Roles.TeamMember;
    public DateTime JoinedAt { get; set; }
    public MemberStatus Status { get; set; } = MemberStatus.Active;

    public Team Team { get; set; } = null!;
}
