using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Queries;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class GetAttachmentsQueryHandlerTests
{
    private readonly Mock<ITaskAttachmentRepository> _attachmentRepo = new();
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly GetAttachmentsQueryHandler _handler;

    public GetAttachmentsQueryHandlerTests()
    {
        _handler = new GetAttachmentsQueryHandler(_attachmentRepo.Object, _taskRepo.Object, _teamAccess.Object);
    }

    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        _taskRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

        var act = () => _handler.Handle(new GetAttachmentsQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotMember_ThrowsForbiddenException()
    {
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid() };
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(false);

        var act = () => _handler.Handle(new GetAttachmentsQuery(task.Id, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenValid_ReturnsAttachments()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var task = new TaskItem { Id = taskId, TeamId = Guid.NewGuid() };
        var attachments = new List<TaskAttachment>
        {
            new() { Id = Guid.NewGuid(), FileName = "doc.pdf", FilePath = "uploads/tasks/123/doc.pdf", FileSizeBytes = 1024, UploadedBy = userId }
        };

        _taskRepo.Setup(r => r.GetByIdAsync(taskId)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, userId)).ReturnsAsync(true);
        _attachmentRepo.Setup(r => r.GetByTaskIdAsync(taskId)).ReturnsAsync(attachments);

        var result = await _handler.Handle(new GetAttachmentsQuery(taskId, userId), CancellationToken.None);

        result.Should().HaveCount(1);
        result[0].FileName.Should().Be("doc.pdf");
        result[0].FileUrl.Should().StartWith("/");
    }
}
