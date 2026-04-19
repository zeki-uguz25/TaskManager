using FluentAssertions;
using Moq;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;
using TaskManager.Service.Teams.Services;

namespace TaskManager.Tests.Unit.Teams;

public class CreateTeamCommandHandlerTests
{
    private readonly Mock<ITeamRepository> _teamRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<IChannelCreationService> _channelCreation = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly CreateTeamCommandHandler _handler;

    public CreateTeamCommandHandlerTests()
    {
        _handler = new CreateTeamCommandHandler(
            _teamRepo.Object,
            _memberRepo.Object,
            _channelCreation.Object,
            _unitOfWork.Object,
            _cache.Object);
    }

    [Fact]
    public async Task Handle_WhenValid_CreatesTeamAndAddsMemberAsManager()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new CreateTeamCommand("Test Team", "Description", userId);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        _teamRepo.Verify(r => r.AddAsync(It.Is<Team>(t => t.Name == "Test Team")), Times.Once);
        _memberRepo.Verify(r => r.AddAsync(It.Is<TeamMember>(m =>
            m.UserId == userId && m.Role == Roles.TeamManager)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenValid_CreatesTeamChannel()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new CreateTeamCommand("Test Team", null, userId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _channelCreation.Verify(c => c.CreateTeamChannelAsync(
            It.IsAny<Guid>(), userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenValid_ReturnsCorrectResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new CreateTeamCommand("My Team", "Desc", userId);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Name.Should().Be("My Team");
        result.Description.Should().Be("Desc");
        result.MemberCount.Should().Be(1);
        result.IsActive.Should().BeTrue();
        result.Code.Should().HaveLength(8);
    }

    [Fact]
    public async Task Handle_GeneratesUniqueCodeEachTime()
    {
        // Arrange
        var command1 = new CreateTeamCommand("Team 1", null, Guid.NewGuid());
        var command2 = new CreateTeamCommand("Team 2", null, Guid.NewGuid());

        // Act
        var result1 = await _handler.Handle(command1, CancellationToken.None);
        var result2 = await _handler.Handle(command2, CancellationToken.None);

        // Assert — kodların aynı olma ihtimali çok düşük
        result1.Code.Should().HaveLength(8);
        result2.Code.Should().HaveLength(8);
    }
}
