using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Core.Authorization;
using TaskManager.Service.Notification.Commands;
using TaskManager.Service.Notification.Permissions;
using TaskManager.Service.Notification.Queries;

namespace TaskManager.Service.Notification.Controllers;

[Authorize]
[ApiController]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;

    public NotificationsController(IMediator mediator, ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    // Returns notifications for the current user, optionally filtered to unread only.
    [HttpGet]
    [Authorize(Policy = NotificationPermissions.View)]
    public async Task<IActionResult> GetMyNotifications([FromQuery] bool unreadOnly = false)
    {
        return Ok(await _mediator.Send(new GetMyNotificationsQuery(_currentUser.UserId, unreadOnly)));
    }

    // Marks all notifications for the current user as read.
    [HttpPost("read")]
    [Authorize(Policy = NotificationPermissions.MarkAsRead)]
    public async Task<IActionResult> MarkAllAsRead()
    {
        await _mediator.Send(new MarkNotificationsAsReadCommand(_currentUser.UserId));
        return Ok();
    }
}
