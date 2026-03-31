using FluentAssertions;
using Moq;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Messaging.Commands;

namespace TaskManager.Tests.Unit.Messaging;

public class CreatePrivateChannelCommandHandlerTests
{
    private readonly Mock<IChatChannelRepository> _channelRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly CreatePrivateChannelCommandHandler _handler;

    public CreatePrivateChannelCommandHandlerTests()
    {
        _handler = new CreatePrivateChannelCommandHandler(_channelRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenChannelAlreadyExists_ReturnsExisting()
    {
        var userId1 = Guid.NewGuid();
        var userId2 = Guid.NewGuid();
        var existing = new ChatChannel { Id = Guid.NewGuid(), Name = "private", Type = ChannelType.Private };

        _channelRepo.Setup(r => r.GetPrivateChannelAsync(userId1, userId2)).ReturnsAsync(existing);

        var result = await _handler.Handle(new CreatePrivateChannelCommand(userId1, userId2), CancellationToken.None);

        result.Id.Should().Be(existing.Id);
        _channelRepo.Verify(r => r.AddAsync(It.IsAny<ChatChannel>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenNoExistingChannel_CreatesNewChannel()
    {
        var userId1 = Guid.NewGuid();
        var userId2 = Guid.NewGuid();

        _channelRepo.Setup(r => r.GetPrivateChannelAsync(userId1, userId2)).ReturnsAsync((ChatChannel?)null);

        var result = await _handler.Handle(new CreatePrivateChannelCommand(userId1, userId2), CancellationToken.None);

        result.Type.Should().Be(ChannelType.Private.ToString());
        _channelRepo.Verify(r => r.AddAsync(It.IsAny<ChatChannel>()), Times.Once);
        _channelRepo.Verify(r => r.AddParticipantAsync(It.Is<ChatChannelParticipant>(p => p.UserId == userId1)), Times.Once);
        _channelRepo.Verify(r => r.AddParticipantAsync(It.Is<ChatChannelParticipant>(p => p.UserId == userId2)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
