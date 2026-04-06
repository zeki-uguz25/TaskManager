using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Service.Performance.Queries;

namespace TaskManager.Service.Performance.Controllers;

[Authorize]
[ApiController]
[Route("api/performance")]
public class PerformanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public PerformanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Returns performance metrics for all members of a team.
    [HttpGet("team/{teamId}")]
    public async Task<IActionResult> GetTeamPerformance(Guid teamId)
    {
        var result = await _mediator.Send(new GetTeamPerformanceQuery(teamId));
        return Ok(result);
    }
}
