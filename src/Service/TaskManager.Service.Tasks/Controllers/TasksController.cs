using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Core.Authorization;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Tasks.Permissions;
using TaskManager.Service.Tasks.Queries;
using Microsoft.AspNetCore.Http;

namespace TaskManager.Service.Tasks.Controllers;

[Authorize]
[ApiController]
[Route("api/tasks")]
public class TasksController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;

    public TasksController(IMediator mediator, ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    // Creates a new task within a team, optionally nested under a parent task.
    [HttpPost]
    [Authorize(Policy = TasksPermissions.Create)]
    public async Task<IActionResult> Create([FromBody] CreateTaskRequest request)
    {
        return Ok(await _mediator.Send(new CreateTaskCommand(
            request.Title, request.Description, request.TeamId, request.ParentTaskId,
            _currentUser.UserId, request.Importance, request.MaxAssigneeCount, request.Deadline)));
    }

    // Returns all tasks assigned to or created by the current user.
    [HttpGet("my")]
    [Authorize(Policy = TasksPermissions.View)]
    public async Task<IActionResult> GetMyTasks()
    {
        return Ok(await _mediator.Send(new GetMyTasksQuery(_currentUser.UserId)));
    }

    // Returns all tasks belonging to a specific team.
    [HttpGet("team/{teamId}")]
    [Authorize(Policy = TasksPermissions.View)]
    public async Task<IActionResult> GetTeamTasks(Guid teamId)
    {
        return Ok(await _mediator.Send(new GetTeamTasksQuery(teamId, _currentUser.UserId)));
    }

    // Returns the full details of a specific task by its ID.
    [HttpGet("{taskId}")]
    [Authorize(Policy = TasksPermissions.View)]
    public async Task<IActionResult> GetById(Guid taskId)
    {
        return Ok(await _mediator.Send(new GetTaskByIdQuery(taskId, _currentUser.UserId)));
    }

    // Updates the title, description, importance, assignee limit, or deadline of a task.
    [HttpPut("{taskId}")]
    [Authorize(Policy = TasksPermissions.Update)]
    public async Task<IActionResult> Update(Guid taskId, [FromBody] UpdateTaskRequest request)
    {
        await _mediator.Send(new UpdateTaskCommand(
            taskId, _currentUser.UserId, request.Title, request.Description,
            request.Importance, request.MaxAssigneeCount, request.Deadline));
        return Ok();
    }

    // Deletes the specified task permanently.
    [HttpDelete("{taskId}")]
    [Authorize(Policy = TasksPermissions.Delete)]
    public async Task<IActionResult> Delete(Guid taskId)
    {
        await _mediator.Send(new DeleteTaskCommand(taskId, _currentUser.UserId));
        return Ok();
    }

    // Directly assigns a specific user to the given task.
    [HttpPost("{taskId}/assign")]
    [Authorize(Policy = TasksPermissions.Assign)]
    public async Task<IActionResult> Assign(Guid taskId, [FromBody] AssignTaskRequest request)
    {
        await _mediator.Send(new AssignTaskCommand(taskId, request.TargetUserId, _currentUser.UserId));
        return Ok();
    }

    // Submits a voluntary application for the current user to be assigned to a task.
    [HttpPost("{taskId}/apply")]
    [Authorize(Policy = TasksPermissions.Apply)]
    public async Task<IActionResult> Apply(Guid taskId, [FromBody] ApplyForTaskRequest request)
    {
        await _mediator.Send(new ApplyForTaskCommand(taskId, _currentUser.UserId, request.Note));
        return Ok();
    }

    // Approves or rejects a user's application to be assigned to a task.
    [HttpPost("applications/{applicationId}/process")]
    [Authorize(Policy = TasksPermissions.ApproveApplication)]
    public async Task<IActionResult> ProcessApplication(Guid applicationId, [FromQuery] bool approve)
    {
        await _mediator.Send(new ApproveApplicationCommand(applicationId, _currentUser.UserId, approve));
        return Ok();
    }

    // Changes the overall status of a task (e.g. approve, reject, complete).
    [HttpPost("{taskId}/status")]
    [Authorize(Policy = TasksPermissions.ChangeStatus)]
    public async Task<IActionResult> ChangeStatus(Guid taskId, [FromBody] ChangeTaskStatusRequest request)
    {
        await _mediator.Send(new ChangeTaskStatusCommand(taskId, _currentUser.UserId, request.Action, request.RejectionReason));
        return Ok();
    }

    // Updates the current user's personal assignment status for a task (e.g. in progress, done).
    [HttpPost("{taskId}/my-status")]
    [Authorize(Policy = TasksPermissions.ChangeAssignmentStatus)]
    public async Task<IActionResult> ChangeMyAssignmentStatus(Guid taskId, [FromBody] ChangeAssignmentStatusRequest request)
    {
        await _mediator.Send(new ChangeAssignmentStatusCommand(taskId, _currentUser.UserId, request.Status));
        return Ok();
    }

    // Returns all file attachments for a specific task.
    [HttpGet("{taskId}/attachments")]
    [Authorize(Policy = TasksPermissions.View)]
    public async Task<IActionResult> GetAttachments(Guid taskId)
    {
        return Ok(await _mediator.Send(new GetAttachmentsQuery(taskId, _currentUser.UserId)));
    }

    // Uploads a file attachment to the specified task.
    [HttpPost("{taskId}/attachments")]
    [Authorize(Policy = TasksPermissions.View)]
    public async Task<IActionResult> UploadAttachment(Guid taskId, IFormFile file)
    {
        return Ok(await _mediator.Send(new UploadAttachmentCommand(taskId, _currentUser.UserId, file)));
    }

    // Deletes a specific file attachment from a task.
    [HttpDelete("attachments/{attachmentId}")]
    [Authorize(Policy = TasksPermissions.View)]
    public async Task<IActionResult> DeleteAttachment(Guid attachmentId)
    {
        await _mediator.Send(new DeleteAttachmentCommand(attachmentId, _currentUser.UserId));
        return Ok();
    }
}
