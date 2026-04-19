using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class UpdateTeamCommandHandlerTests
{
    private readonly Mock<ITeamRepository> _teamRepo = new();
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly UpdateTeamCommandHandler _handler;

    public UpdateTeamCommandHandlerTests()
    {
        _handler = new UpdateTeamCommandHandler(
            _teamRepo.Object,
            _memberRepo.Object,
            _unitOfWork.Object,
            _cache.Object);
    }

    [Fact]
    public async Task Handle_WhenRequesterNotManager_ThrowsForbiddenException()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _memberRepo.Setup(r => r.GetAsync(teamId, userId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamMember });

        var act = () => _handler.Handle(new UpdateTeamCommand(teamId, userId, "New Name", null), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenRequesterNotFound_ThrowsForbiddenException()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _memberRepo.Setup(r => r.GetAsync(teamId, userId)).ReturnsAsync((TeamMember?)null);

        var act = () => _handler.Handle(new UpdateTeamCommand(teamId, userId, "New Name", null), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenTeamNotFound_ThrowsNotFoundException()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _memberRepo.Setup(r => r.GetAsync(teamId, userId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamManager });
        _teamRepo.Setup(r => r.GetByIdAsync(teamId)).ReturnsAsync((Team?)null);

        var act = () => _handler.Handle(new UpdateTeamCommand(teamId, userId, "New Name", null), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenValid_UpdatesTeamAndSaves()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var team = new Team { Id = teamId, Name = "Old Name", Description = "Old Desc" };

        _memberRepo.Setup(r => r.GetAsync(teamId, userId))
            .ReturnsAsync(new TeamMember { Role = Roles.TeamManager });
        _teamRepo.Setup(r => r.GetByIdAsync(teamId)).ReturnsAsync(team);

        await _handler.Handle(new UpdateTeamCommand(teamId, userId, "New Name", "New Desc"), CancellationToken.None);

        team.Name.Should().Be("New Name");
        team.Description.Should().Be("New Desc");
        _teamRepo.Verify(r => r.Update(team), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
