using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Core.Authorization;
using TaskManager.Service.Teams.Commands;
using TaskManager.Service.Teams.DTOs;
using TaskManager.Service.Teams.Permissions;
using TaskManager.Service.Teams.Queries;

namespace TaskManager.Service.Teams.Controllers;

[Authorize]
[ApiController]
[Route("api/teams")]
public class TeamsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;

    public TeamsController(IMediator mediator, ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    // Creates a new team with the current user as the owner.
    [HttpPost]
    [Authorize(Policy = TeamsPermissions.Create)]
    public async Task<IActionResult> Create([FromBody] CreateTeamRequest request)
    {
        return Ok(await _mediator.Send(new CreateTeamCommand(request.Name, request.Description, _currentUser.UserId)));
    }

    // Returns all teams that the current user is a member of.
    [HttpGet("my")]
    [Authorize(Policy = TeamsPermissions.View)]
    public async Task<IActionResult> GetMyTeams()
    {
        return Ok(await _mediator.Send(new GetMyTeamsQuery(_currentUser.UserId)));
    }

    // Returns a list of all teams available in the system.
    [HttpGet]
    [Authorize(Policy = TeamsPermissions.View)]
    public async Task<IActionResult> GetAllTeams()
    {
        return Ok(await _mediator.Send(new GetAllTeamsQuery(null)));
    }

    // Searches for teams by name using a query string filter.
    [HttpGet("search")]
    [Authorize(Policy = TeamsPermissions.View)]
    public async Task<IActionResult> SearchTeams([FromQuery] string name)
    {
        return Ok(await _mediator.Send(new GetAllTeamsQuery(name)));
    }

    // Returns the details of a specific team by its ID.
    [HttpGet("{teamId}")]
    [Authorize(Policy = TeamsPermissions.View)]
    public async Task<IActionResult> GetById(Guid teamId)
    {
        return Ok(await _mediator.Send(new GetTeamByIdQuery(teamId, _currentUser.UserId)));
    }

    // Updates the name or description of an existing team.
    [HttpPut("{teamId}")]
    [Authorize(Policy = TeamsPermissions.Update)]
    public async Task<IActionResult> Update(Guid teamId, [FromBody] UpdateTeamRequest request)
    {
        await _mediator.Send(new UpdateTeamCommand(teamId, _currentUser.UserId, request.Name, request.Description));
        return Ok();
    }

    // Submits a request for the current user to join a team using an invite code.
    [HttpPost("join")]
    [Authorize(Policy = TeamsPermissions.Join)]
    public async Task<IActionResult> Join([FromBody] JoinTeamRequest request)
    {
        await _mediator.Send(new JoinTeamCommand(request.TeamCode, _currentUser.UserId));
        return Ok();
    }

    // Removes the current user from the specified team.
    [HttpPost("{teamId}/leave")]
    [Authorize(Policy = TeamsPermissions.Leave)]
    public async Task<IActionResult> Leave(Guid teamId)
    {
        await _mediator.Send(new LeaveTeamCommand(teamId, _currentUser.UserId));
        return Ok();
    }

    // Removes a specific member from the team by a manager or owner.
    [HttpPost("{teamId}/kick/{targetUserId}")]
    [Authorize(Policy = TeamsPermissions.Kick)]
    public async Task<IActionResult> Kick(Guid teamId, Guid targetUserId)
    {
        await _mediator.Send(new KickMemberCommand(teamId, targetUserId, _currentUser.UserId));
        return Ok();
    }

    // Changes the role of a team member (e.g. from member to manager).
    [HttpPut("{teamId}/members/{targetUserId}/role")]
    [Authorize(Policy = TeamsPermissions.ChangeRole)]
    public async Task<IActionResult> ChangeRole(Guid teamId, Guid targetUserId, [FromBody] ChangeRoleRequest request)
    {
        await _mediator.Send(new ChangeRoleCommand(teamId, targetUserId, _currentUser.UserId, request.NewRole));
        return Ok();
    }

    // Returns all pending join requests for a team. Accessible by team managers and owners.
    [HttpGet("{teamId}/join-requests")]
    [Authorize(Policy = TeamsPermissions.ViewJoinRequests)]
    public async Task<IActionResult> GetPendingJoinRequests(Guid teamId)
    {
        return Ok(await _mediator.Send(new GetPendingJoinRequestsQuery(teamId, _currentUser.UserId)));
    }

    // Approves a pending join request, admitting the applicant into the team.
    [HttpPost("join-requests/{requestId}/approve")]
    [Authorize(Policy = TeamsPermissions.ApproveJoinRequest)]
    public async Task<IActionResult> ApproveJoinRequest(Guid requestId)
    {
        await _mediator.Send(new ApproveJoinRequestCommand(requestId, _currentUser.UserId));
        return Ok();
    }

    // Rejects a pending join request, denying the applicant entry into the team.
    [HttpPost("join-requests/{requestId}/reject")]
    [Authorize(Policy = TeamsPermissions.RejectJoinRequest)]
    public async Task<IActionResult> RejectJoinRequest(Guid requestId)
    {
        await _mediator.Send(new RejectJoinRequestCommand(requestId, _currentUser.UserId));
        return Ok();
    }

    // Sends a team invitation to a specific user.
    [HttpPost("{teamId}/invites/{targetUserId}")]
    [Authorize(Policy = TeamsPermissions.View)]
    public async Task<IActionResult> SendInvite(Guid teamId, Guid targetUserId)
    {
        await _mediator.Send(new SendInviteCommand(teamId, targetUserId, _currentUser.UserId));
        return Ok();
    }

    // Returns all pending team invitations received by the current user.
    [HttpGet("invites/my")]
    [Authorize(Policy = TeamsPermissions.View)]
    public async Task<IActionResult> GetMyInvites()
    {
        return Ok(await _mediator.Send(new GetMyInvitesQuery(_currentUser.UserId)));
    }

    // Accepts or declines a team invitation sent to the current user.
    [HttpPost("invites/{inviteId}/respond")]
    [Authorize(Policy = TeamsPermissions.View)]
    public async Task<IActionResult> RespondToInvite(Guid inviteId, [FromBody] RespondToInviteRequest request)
    {
        await _mediator.Send(new RespondToInviteCommand(inviteId, _currentUser.UserId, request.Accept));
        return Ok();
    }

    // Initiates a vote to elect or remove a manager within the team.
    [HttpPost("{teamId}/votes")]
    [Authorize(Policy = TeamsPermissions.InitiateVote)]
    public async Task<IActionResult> InitiateVote(Guid teamId, [FromBody] InitiateManagerVoteRequest request)
    {
        return Ok(await _mediator.Send(new InitiateManagerVoteCommand(teamId, request.TargetManagerId, _currentUser.UserId, request.Title)));
    }

    // Casts the current user's vote in an active team manager vote session.
    [HttpPost("{teamId}/votes/{sessionId}/cast")]
    [Authorize(Policy = TeamsPermissions.CastVote)]
    public async Task<IActionResult> CastVote(Guid teamId, Guid sessionId, [FromBody] CastVoteRequest request)
    {
        await _mediator.Send(new CastVoteCommand(sessionId, teamId, _currentUser.UserId, request.Choice));
        return Ok();
    }
}
