using MediatR;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Notification.Commands;

public class MarkNotificationsAsReadCommand : IRequest
{
    public Guid UserId { get; set; }

    public MarkNotificationsAsReadCommand(Guid userId)
    {
        UserId = userId;
    }
}

public class MarkNotificationsAsReadCommandHandler : IRequestHandler<MarkNotificationsAsReadCommand>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MarkNotificationsAsReadCommandHandler(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(MarkNotificationsAsReadCommand request, CancellationToken cancellationToken)
    {
        await _notificationRepository.MarkAllAsReadAsync(request.UserId);
    }
}
