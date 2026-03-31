using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class DeleteAttachmentCommandHandlerTests
{
    private readonly Mock<ITaskAttachmentRepository> _attachmentRepo = new();
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<IWebHostEnvironment> _env = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly DeleteAttachmentCommandHandler _handler;

    public DeleteAttachmentCommandHandlerTests()
    {
        _env.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());

        _handler = new DeleteAttachmentCommandHandler(
            _attachmentRepo.Object,
            _taskRepo.Object,
            _teamAccess.Object,
            _env.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenAttachmentNotFound_ThrowsNotFoundException()
    {
        _attachmentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskAttachment?)null);

        var act = () => _handler.Handle(new DeleteAttachmentCommand(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        var attachment = new TaskAttachment { Id = Guid.NewGuid(), TaskId = Guid.NewGuid(), FilePath = "uploads/tasks/test/file.pdf" };

        _attachmentRepo.Setup(r => r.GetByIdAsync(attachment.Id)).ReturnsAsync(attachment);
        _taskRepo.Setup(r => r.GetByIdAsync(attachment.TaskId)).ReturnsAsync((TaskItem?)null);

        var act = () => _handler.Handle(new DeleteAttachmentCommand(attachment.Id, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotManagerAndNotUploader_ThrowsForbiddenException()
    {
        var uploaderId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();
        var attachment = new TaskAttachment { Id = Guid.NewGuid(), TaskId = Guid.NewGuid(), UploadedBy = uploaderId, FilePath = "uploads/tasks/test/file.pdf" };
        var task = new TaskItem { Id = attachment.TaskId, TeamId = Guid.NewGuid() };

        _attachmentRepo.Setup(r => r.GetByIdAsync(attachment.Id)).ReturnsAsync(attachment);
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, requesterId)).ReturnsAsync(false);

        var act = () => _handler.Handle(new DeleteAttachmentCommand(attachment.Id, requesterId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenIsUploader_SoftDeletesAttachment()
    {
        var uploaderId = Guid.NewGuid();
        var attachment = new TaskAttachment { Id = Guid.NewGuid(), TaskId = Guid.NewGuid(), UploadedBy = uploaderId, FilePath = "uploads/tasks/test/file.pdf" };
        var task = new TaskItem { Id = attachment.TaskId, TeamId = Guid.NewGuid() };

        _attachmentRepo.Setup(r => r.GetByIdAsync(attachment.Id)).ReturnsAsync(attachment);
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, uploaderId)).ReturnsAsync(false);

        await _handler.Handle(new DeleteAttachmentCommand(attachment.Id, uploaderId), CancellationToken.None);

        _attachmentRepo.Verify(r => r.SoftDelete(attachment), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenIsManager_SoftDeletesAttachment()
    {
        var managerId = Guid.NewGuid();
        var attachment = new TaskAttachment { Id = Guid.NewGuid(), TaskId = Guid.NewGuid(), UploadedBy = Guid.NewGuid(), FilePath = "uploads/tasks/test/file.pdf" };
        var task = new TaskItem { Id = attachment.TaskId, TeamId = Guid.NewGuid() };

        _attachmentRepo.Setup(r => r.GetByIdAsync(attachment.Id)).ReturnsAsync(attachment);
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsManagerAsync(task.TeamId, managerId)).ReturnsAsync(true);

        await _handler.Handle(new DeleteAttachmentCommand(attachment.Id, managerId), CancellationToken.None);

        _attachmentRepo.Verify(r => r.SoftDelete(attachment), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
