using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface IMessageRepository
{
    Task<IEnumerable<Message>> GetByChannelIdAsync(Guid channelId, int page, int pageSize);
    Task AddAsync(Message message);
    Task AddReceiverAsync(MessageReceiver receiver);
    Task MarkAsReadAsync(Guid channelId, Guid userId);
}
