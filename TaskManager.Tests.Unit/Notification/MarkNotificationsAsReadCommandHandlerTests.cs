using Moq;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Notification.Commands;

namespace TaskManager.Tests.Unit.Notification;

public class MarkNotificationsAsReadCommandHandlerTests
{
    private readonly Mock<INotificationRepository> _notificationRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly MarkNotificationsAsReadCommandHandler _handler;

    public MarkNotificationsAsReadCommandHandlerTests()
    {
        _handler = new MarkNotificationsAsReadCommandHandler(_notificationRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_CallsMarkAllAsRead()
    {
        var userId = Guid.NewGuid();

        await _handler.Handle(new MarkNotificationsAsReadCommand(userId), CancellationToken.None);

        _notificationRepo.Verify(r => r.MarkAllAsReadAsync(userId), Times.Once);
    }
}
