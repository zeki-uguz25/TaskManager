using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Core.Authorization;
using TaskManager.Service.Messaging.Commands;
using TaskManager.Service.Messaging.Permissions;
using TaskManager.Service.Messaging.Queries;

namespace TaskManager.Service.Messaging.Controllers;

[Authorize]
[ApiController]
[Route("api/messaging")]
public class MessagingController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;

    public MessagingController(IMediator mediator, ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    // Returns all messaging channels the current user is a member of.
    [HttpGet("channels")]
    [Authorize(Policy = MessagingPermissions.ViewMessages)]
    public async Task<IActionResult> GetMyChannels()
    {
        return Ok(await _mediator.Send(new GetMyChannelsQuery(_currentUser.UserId)));
    }

    // Creates a private direct message channel between the current user and a target user.
    [HttpPost("channels/private")]
    [Authorize(Policy = MessagingPermissions.CreateChannel)]
    public async Task<IActionResult> CreatePrivateChannel([FromBody] CreatePrivateChannelRequest request)
    {
        return Ok(await _mediator.Send(new CreatePrivateChannelCommand(_currentUser.UserId, request.TargetUserId)));
    }

    // Returns a paginated list of messages in the specified channel.
    [HttpGet("channels/{channelId}/messages")]
    [Authorize(Policy = MessagingPermissions.ViewMessages)]
    public async Task<IActionResult> GetMessages(Guid channelId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return Ok(await _mediator.Send(new GetChannelMessagesQuery(channelId, _currentUser.UserId, page, pageSize)));
    }

    // Sends a new message to the specified channel.
    [HttpPost("channels/{channelId}/messages")]
    [Authorize(Policy = MessagingPermissions.SendMessage)]
    public async Task<IActionResult> SendMessage(Guid channelId, [FromBody] SendMessageRequest request)
    {
        return Ok(await _mediator.Send(new SendMessageCommand(channelId, _currentUser.UserId, request.Content)));
    }

    // Marks all messages in the specified channel as read for the current user.
    [HttpPost("channels/{channelId}/read")]
    [Authorize(Policy = MessagingPermissions.MarkAsRead)]
    public async Task<IActionResult> MarkAsRead(Guid channelId)
    {
        await _mediator.Send(new MarkAsReadCommand(channelId, _currentUser.UserId));
        return Ok();
    }
}
