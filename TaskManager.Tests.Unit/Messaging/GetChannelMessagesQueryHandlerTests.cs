using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Messaging.Queries;

namespace TaskManager.Tests.Unit.Messaging;

public class GetChannelMessagesQueryHandlerTests
{
    private readonly Mock<IChatChannelRepository> _channelRepo = new();
    private readonly Mock<IMessageRepository> _messageRepo = new();
    private readonly GetChannelMessagesQueryHandler _handler;

    public GetChannelMessagesQueryHandlerTests()
    {
        _handler = new GetChannelMessagesQueryHandler(_channelRepo.Object, _messageRepo.Object);
    }

    [Fact]
    public async Task Handle_WhenChannelNotFound_ThrowsNotFoundException()
    {
        _channelRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((ChatChannel?)null);

        var act = () => _handler.Handle(new GetChannelMessagesQuery(Guid.NewGuid(), Guid.NewGuid(), 1, 20), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotParticipant_ThrowsForbiddenException()
    {
        var channelId = Guid.NewGuid();
        _channelRepo.Setup(r => r.GetByIdAsync(channelId)).ReturnsAsync(new ChatChannel { Id = channelId });
        _channelRepo.Setup(r => r.IsParticipantAsync(channelId, It.IsAny<Guid>())).ReturnsAsync(false);

        var act = () => _handler.Handle(new GetChannelMessagesQuery(channelId, Guid.NewGuid(), 1, 20), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenValid_ReturnsMessages()
    {
        var channelId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var messages = new List<Message>
        {
            new() { Id = Guid.NewGuid(), ChannelId = channelId, SenderId = userId, Content = "hi", Receivers = new List<MessageReceiver>() }
        };

        _channelRepo.Setup(r => r.GetByIdAsync(channelId)).ReturnsAsync(new ChatChannel { Id = channelId });
        _channelRepo.Setup(r => r.IsParticipantAsync(channelId, userId)).ReturnsAsync(true);
        _messageRepo.Setup(r => r.GetByChannelIdAsync(channelId, 1, 20)).ReturnsAsync(messages);

        var result = await _handler.Handle(new GetChannelMessagesQuery(channelId, userId, 1, 20), CancellationToken.None);

        result.Messages.Should().HaveCount(1);
        result.Messages[0].Content.Should().Be("hi");
    }

    [Fact]
    public async Task Handle_WhenPageLessThan1_DefaultsTo1()
    {
        var channelId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _channelRepo.Setup(r => r.GetByIdAsync(channelId)).ReturnsAsync(new ChatChannel { Id = channelId });
        _channelRepo.Setup(r => r.IsParticipantAsync(channelId, userId)).ReturnsAsync(true);
        _messageRepo.Setup(r => r.GetByChannelIdAsync(channelId, 1, 20)).ReturnsAsync(new List<Message>());

        await _handler.Handle(new GetChannelMessagesQuery(channelId, userId, 0, 0), CancellationToken.None);

        _messageRepo.Verify(r => r.GetByChannelIdAsync(channelId, 1, 20), Times.Once);
    }
}
