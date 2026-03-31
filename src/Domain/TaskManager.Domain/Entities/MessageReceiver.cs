using TaskManager.Core.Entity;

namespace TaskManager.Domain.Entities;

public class MessageReceiver : Entity
{
    public Guid MessageId { get; set; }
    public Guid UserId { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }

    public Message Message { get; set; } = null!;
}
