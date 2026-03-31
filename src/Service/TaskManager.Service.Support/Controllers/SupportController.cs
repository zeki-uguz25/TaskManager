using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Core.Authorization;
using TaskManager.Service.Support.Commands;
using TaskManager.Service.Support.Permissions;
using TaskManager.Service.Support.Queries;

namespace TaskManager.Service.Support.Controllers;

[Authorize]
[ApiController]
[Route("api/support")]
public class SupportController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;

    public SupportController(IMediator mediator, ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    // Creates a new support ticket submitted by the current user.
    [HttpPost]
    [Authorize(Policy = SupportPermissions.CreateTicket)]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request)
    {
        return Ok(await _mediator.Send(new CreateTicketCommand(
            _currentUser.UserId, request.Subject, request.Body)));
    }

    // Returns all support tickets submitted by the current user.
    [HttpGet("my")]
    [Authorize(Policy = SupportPermissions.ViewMyTickets)]
    public async Task<IActionResult> GetMyTickets()
    {
        return Ok(await _mediator.Send(new GetMyTicketsQuery(_currentUser.UserId)));
    }

    // Returns the details of a specific support ticket; admins can view any ticket.
    [HttpGet("{ticketId}")]
    [Authorize(Policy = SupportPermissions.ViewMyTickets)]
    public async Task<IActionResult> GetById(Guid ticketId)
    {
        var isAdminOrModerator = User.HasClaim("permission", SupportPermissions.ViewAllTickets);
        return Ok(await _mediator.Send(new GetTicketByIdQuery(ticketId, _currentUser.UserId, isAdminOrModerator)));
    }

    // Returns all support tickets, optionally filtered by status. Accessible by admin and moderator only.
    [HttpGet]
    [Authorize(Policy = SupportPermissions.ViewAllTickets)]
    public async Task<IActionResult> GetAll([FromQuery] string? status)
    {
        return Ok(await _mediator.Send(new GetAllTicketsQuery(status)));
    }

    // Adds an official response to a support ticket. Accessible by admin and moderator only.
    [HttpPost("{ticketId}/respond")]
    [Authorize(Policy = SupportPermissions.RespondToTicket)]
    public async Task<IActionResult> Respond(Guid ticketId, [FromBody] RespondToTicketRequest request)
    {
        return Ok(await _mediator.Send(new RespondToTicketCommand(ticketId, request.Response)));
    }

    // Closes an open support ticket, preventing further responses.
    [HttpPost("{ticketId}/close")]
    [Authorize(Policy = SupportPermissions.CloseTicket)]
    public async Task<IActionResult> Close(Guid ticketId)
    {
        await _mediator.Send(new CloseTicketCommand(ticketId, _currentUser.UserId));
        return Ok();
    }
}
