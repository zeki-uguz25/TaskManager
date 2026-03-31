using TaskManager.Core.Entity;

namespace TaskManager.Domain.Entities;

public class Message : AuditableEntity
{
    public Guid ChannelId { get; set; }
    public Guid SenderId { get; set; }
    public string Content { get; set; } = string.Empty;

    public ChatChannel Channel { get; set; } = null!;
    public ICollection<MessageReceiver> Receivers { get; set; } = [];
}
