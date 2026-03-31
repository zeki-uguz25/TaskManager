using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Notification.Queries;

namespace TaskManager.Tests.Unit.Notification;

public class GetMyNotificationsQueryHandlerTests
{
    private readonly Mock<INotificationRepository> _notificationRepo = new();
    private readonly GetMyNotificationsQueryHandler _handler;

    public GetMyNotificationsQueryHandlerTests()
    {
        _handler = new GetMyNotificationsQueryHandler(_notificationRepo.Object);
    }

    [Fact]
    public async Task Handle_ReturnsNotificationsForUser()
    {
        var userId = Guid.NewGuid();
        var notifications = new List<Domain.Entities.Notification>
        {
            new() { Id = Guid.NewGuid(), UserId = userId, Title = "T1", Message = "M1", Type = NotificationType.TaskAssigned, IsRead = false },
            new() { Id = Guid.NewGuid(), UserId = userId, Title = "T2", Message = "M2", Type = NotificationType.TaskDeleted, IsRead = true }
        };

        _notificationRepo.Setup(r => r.GetByUserIdAsync(userId, false)).ReturnsAsync(notifications);

        var result = await _handler.Handle(new GetMyNotificationsQuery(userId, false), CancellationToken.None);

        result.Notifications.Should().HaveCount(2);
        result.Notifications[0].Title.Should().Be("T1");
    }

    [Fact]
    public async Task Handle_WhenUnreadOnly_PassesFlagToRepository()
    {
        var userId = Guid.NewGuid();
        _notificationRepo.Setup(r => r.GetByUserIdAsync(userId, true)).ReturnsAsync(new List<Domain.Entities.Notification>());

        await _handler.Handle(new GetMyNotificationsQuery(userId, true), CancellationToken.None);

        _notificationRepo.Verify(r => r.GetByUserIdAsync(userId, true), Times.Once);
    }
}
