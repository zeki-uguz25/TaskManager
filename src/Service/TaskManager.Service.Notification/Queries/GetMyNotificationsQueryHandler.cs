using MediatR;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Notification.DTOs;

namespace TaskManager.Service.Notification.Queries;

public class GetMyNotificationsQuery : IRequest<GetMyNotificationsResponse>
{
    public Guid UserId { get; set; }
    public bool UnreadOnly { get; set; }

    public GetMyNotificationsQuery(Guid userId, bool unreadOnly)
    {
        UserId = userId;
        UnreadOnly = unreadOnly;
    }
}

public class GetMyNotificationsResponse
{
    public List<NotificationDto> Notifications { get; set; }

    public GetMyNotificationsResponse(List<NotificationDto> notifications)
    {
        Notifications = notifications;
    }
}

public class GetMyNotificationsQueryHandler : IRequestHandler<GetMyNotificationsQuery, GetMyNotificationsResponse>
{
    private readonly INotificationRepository _notificationRepository;

    public GetMyNotificationsQueryHandler(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<GetMyNotificationsResponse> Handle(GetMyNotificationsQuery request, CancellationToken cancellationToken)
    {
        var notifications = await _notificationRepository.GetByUserIdAsync(request.UserId, request.UnreadOnly);

        var dtos = notifications.Select(n => new NotificationDto(
            n.Id, n.Title, n.Message, n.Type.ToString(), n.IsRead, n.CreatedAt
        )).ToList();

        return new GetMyNotificationsResponse(dtos);
    }
}
