using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Messaging.Commands;

namespace TaskManager.Tests.Unit.Messaging;

public class SendMessageCommandHandlerTests
{
    private readonly Mock<IChatChannelRepository> _channelRepo = new();
    private readonly Mock<IMessageRepository> _messageRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly SendMessageCommandHandler _handler;

    public SendMessageCommandHandlerTests()
    {
        _handler = new SendMessageCommandHandler(_channelRepo.Object, _messageRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenChannelNotFound_ThrowsNotFoundException()
    {
        _channelRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((ChatChannel?)null);

        var act = () => _handler.Handle(new SendMessageCommand(Guid.NewGuid(), Guid.NewGuid(), "hello"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotParticipant_ThrowsForbiddenException()
    {
        var channelId = Guid.NewGuid();
        var channel = new ChatChannel { Id = channelId, Participants = new List<ChatChannelParticipant>() };

        _channelRepo.Setup(r => r.GetByIdAsync(channelId)).ReturnsAsync(channel);
        _channelRepo.Setup(r => r.IsParticipantAsync(channelId, It.IsAny<Guid>())).ReturnsAsync(false);

        var act = () => _handler.Handle(new SendMessageCommand(channelId, Guid.NewGuid(), "hello"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenValid_SavesMessageAndCreatesReceivers()
    {
        var senderId = Guid.NewGuid();
        var receiverId = Guid.NewGuid();
        var channelId = Guid.NewGuid();
        var channel = new ChatChannel
        {
            Id = channelId,
            Participants = new List<ChatChannelParticipant>
            {
                new() { UserId = senderId },
                new() { UserId = receiverId }
            }
        };

        _channelRepo.Setup(r => r.GetByIdAsync(channelId)).ReturnsAsync(channel);
        _channelRepo.Setup(r => r.IsParticipantAsync(channelId, senderId)).ReturnsAsync(true);

        var result = await _handler.Handle(new SendMessageCommand(channelId, senderId, "hello"), CancellationToken.None);

        result.Content.Should().Be("hello");
        result.SenderId.Should().Be(senderId);
        _messageRepo.Verify(r => r.AddAsync(It.IsAny<Message>()), Times.Once);
        _messageRepo.Verify(r => r.AddReceiverAsync(It.Is<MessageReceiver>(mr => mr.UserId == receiverId)), Times.Once);
        _messageRepo.Verify(r => r.AddReceiverAsync(It.Is<MessageReceiver>(mr => mr.UserId == senderId)), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
