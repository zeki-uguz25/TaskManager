using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Messaging.Commands;

namespace TaskManager.Tests.Unit.Messaging;

public class MarkAsReadCommandHandlerTests
{
    private readonly Mock<IChatChannelRepository> _channelRepo = new();
    private readonly Mock<IMessageRepository> _messageRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly MarkAsReadCommandHandler _handler;

    public MarkAsReadCommandHandlerTests()
    {
        _handler = new MarkAsReadCommandHandler(_channelRepo.Object, _messageRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenChannelNotFound_ThrowsNotFoundException()
    {
        _channelRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((ChatChannel?)null);

        var act = () => _handler.Handle(new MarkAsReadCommand(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotParticipant_ThrowsForbiddenException()
    {
        var channelId = Guid.NewGuid();
        _channelRepo.Setup(r => r.GetByIdAsync(channelId)).ReturnsAsync(new ChatChannel { Id = channelId });
        _channelRepo.Setup(r => r.IsParticipantAsync(channelId, It.IsAny<Guid>())).ReturnsAsync(false);

        var act = () => _handler.Handle(new MarkAsReadCommand(channelId, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenValid_MarksMessagesAsRead()
    {
        var channelId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _channelRepo.Setup(r => r.GetByIdAsync(channelId)).ReturnsAsync(new ChatChannel { Id = channelId });
        _channelRepo.Setup(r => r.IsParticipantAsync(channelId, userId)).ReturnsAsync(true);

        await _handler.Handle(new MarkAsReadCommand(channelId, userId), CancellationToken.None);

        _messageRepo.Verify(r => r.MarkAsReadAsync(channelId, userId), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
