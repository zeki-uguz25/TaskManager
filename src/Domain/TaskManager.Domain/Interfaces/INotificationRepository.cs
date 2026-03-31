using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface INotificationRepository
{
    Task<List<Notification>> GetByUserIdAsync(Guid userId, bool unreadOnly = false);
    Task AddAsync(Notification notification);
    Task MarkAllAsReadAsync(Guid userId);
}
