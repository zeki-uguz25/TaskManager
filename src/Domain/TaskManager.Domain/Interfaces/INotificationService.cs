using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Interfaces;

public interface INotificationService
{
    Task SendAsync(Guid userId, string title, string message, NotificationType type, CancellationToken cancellationToken = default);
}
