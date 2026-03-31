using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Tasks.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Tasks;

public class UploadAttachmentCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepo = new();
    private readonly Mock<ITaskAttachmentRepository> _attachmentRepo = new();
    private readonly Mock<ITeamAccessService> _teamAccess = new();
    private readonly Mock<IWebHostEnvironment> _env = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UploadAttachmentCommandHandler _handler;

    public UploadAttachmentCommandHandlerTests()
    {
        _env.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());

        _handler = new UploadAttachmentCommandHandler(
            _taskRepo.Object,
            _attachmentRepo.Object,
            _teamAccess.Object,
            _env.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTaskNotFound_ThrowsNotFoundException()
    {
        _taskRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

        var file = CreateMockFile("test.pdf", 100);
        var act = () => _handler.Handle(new UploadAttachmentCommand(Guid.NewGuid(), Guid.NewGuid(), file), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotMember_ThrowsForbiddenException()
    {
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid() };
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(false);

        var file = CreateMockFile("test.pdf", 100);
        var act = () => _handler.Handle(new UploadAttachmentCommand(task.Id, Guid.NewGuid(), file), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenFileEmpty_ThrowsValidationException()
    {
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid() };
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(true);

        var file = CreateMockFile("test.pdf", 0);
        var act = () => _handler.Handle(new UploadAttachmentCommand(task.Id, Guid.NewGuid(), file), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenFileTooLarge_ThrowsValidationException()
    {
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid() };
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(true);

        var file = CreateMockFile("test.pdf", 11 * 1024 * 1024); // 11MB
        var act = () => _handler.Handle(new UploadAttachmentCommand(task.Id, Guid.NewGuid(), file), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenInvalidExtension_ThrowsValidationException()
    {
        var task = new TaskItem { Id = Guid.NewGuid(), TeamId = Guid.NewGuid() };
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(true);

        var file = CreateMockFile("malware.exe", 100);
        var act = () => _handler.Handle(new UploadAttachmentCommand(task.Id, Guid.NewGuid(), file), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenValid_SavesAttachmentAndReturnsResponse()
    {
        var taskId = Guid.NewGuid();
        var task = new TaskItem { Id = taskId, TeamId = Guid.NewGuid() };

        _taskRepo.Setup(r => r.GetByIdAsync(taskId)).ReturnsAsync(task);
        _teamAccess.Setup(s => s.IsActiveMemberAsync(task.TeamId, It.IsAny<Guid>())).ReturnsAsync(true);

        // Create a real temp file so CopyToAsync works
        var tempDir = Path.Combine(Path.GetTempPath(), "uploads", "tasks", taskId.ToString());
        Directory.CreateDirectory(tempDir);

        var file = CreateRealFile("document.pdf", "pdf content");

        try
        {
            var result = await _handler.Handle(new UploadAttachmentCommand(taskId, Guid.NewGuid(), file), CancellationToken.None);

            result.FileName.Should().Be("document.pdf");
            _attachmentRepo.Verify(r => r.AddAsync(It.IsAny<TaskAttachment>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            // Cleanup
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    private static IFormFile CreateMockFile(string fileName, long length)
    {
        var mock = new Mock<IFormFile>();
        mock.Setup(f => f.FileName).Returns(fileName);
        mock.Setup(f => f.Length).Returns(length);
        return mock.Object;
    }

    private static IFormFile CreateRealFile(string fileName, string content)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }
}
