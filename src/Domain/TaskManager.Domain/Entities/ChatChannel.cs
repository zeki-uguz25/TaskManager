using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class ChatChannel : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public ChannelType Type { get; set; }
    public Guid CreatedBy { get; set; }

    // Takım kanalı için
    public Guid? TeamId { get; set; }

    // Görev kanalı için
    public Guid? TaskId { get; set; }

    // Destek kanalı için
    public Guid? SupportTicketId { get; set; }

    public ICollection<Message> Messages { get; set; } = [];
    public ICollection<ChatChannelParticipant> Participants { get; set; } = [];
}
