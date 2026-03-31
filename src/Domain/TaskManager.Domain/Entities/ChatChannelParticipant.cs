using TaskManager.Core.Entity;

namespace TaskManager.Domain.Entities;

public class ChatChannelParticipant : AuditableEntity
{
    public Guid ChannelId { get; set; }
    public Guid UserId { get; set; }

    public ChatChannel Channel { get; set; } = null!;
}
