using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Messaging.Queries;

namespace TaskManager.Tests.Unit.Messaging;

public class GetMyChannelsQueryHandlerTests
{
    private readonly Mock<IChatChannelRepository> _channelRepo = new();
    private readonly GetMyChannelsQueryHandler _handler;

    public GetMyChannelsQueryHandlerTests()
    {
        _handler = new GetMyChannelsQueryHandler(_channelRepo.Object);
    }

    [Fact]
    public async Task Handle_ReturnsChannelsForUser()
    {
        var userId = Guid.NewGuid();
        var channels = new List<ChatChannel>
        {
            new() { Id = Guid.NewGuid(), Name = "ch1", Type = ChannelType.Private },
            new() { Id = Guid.NewGuid(), Name = "ch2", Type = ChannelType.Team }
        };

        _channelRepo.Setup(r => r.GetByParticipantAsync(userId)).ReturnsAsync(channels);

        var result = await _handler.Handle(new GetMyChannelsQuery(userId), CancellationToken.None);

        result.Channels.Should().HaveCount(2);
        result.Channels[0].Name.Should().Be("ch1");
    }

    [Fact]
    public async Task Handle_WhenNoChannels_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        _channelRepo.Setup(r => r.GetByParticipantAsync(userId)).ReturnsAsync(new List<ChatChannel>());

        var result = await _handler.Handle(new GetMyChannelsQuery(userId), CancellationToken.None);

        result.Channels.Should().BeEmpty();
    }
}
