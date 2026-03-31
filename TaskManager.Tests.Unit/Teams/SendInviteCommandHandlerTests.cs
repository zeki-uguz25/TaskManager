using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Commands;

namespace TaskManager.Tests.Unit.Teams;

public class SendInviteCommandHandlerTests
{
    private readonly Mock<ITeamMemberRepository> _memberRepo = new();
    private readonly Mock<ITeamJoinRequestRepository> _joinRequestRepo = new();
    private readonly Mock<ITeamRepository> _teamRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IEmailService> _emailService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly SendInviteCommandHandler _handler;

    public SendInviteCommandHandlerTests()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskManager.Domain.Entities.User?)null);
        _emailService.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _handler = new SendInviteCommandHandler(
            _memberRepo.Object,
            _joinRequestRepo.Object,
            _teamRepo.Object,
            _userRepo.Object,
            _notificationService.Object,
            _emailService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTeamNotFound_ThrowsNotFoundException()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var act = () => _handler.Handle(new SendInviteCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenInviterNotMember_ThrowsForbiddenException()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var inviterId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetAsync(team.Id, inviterId)).ReturnsAsync((TeamMember?)null);

        var act = () => _handler.Handle(new SendInviteCommand(team.Id, Guid.NewGuid(), inviterId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenInviterIsMember_ThrowsForbiddenException()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var inviterId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetAsync(team.Id, inviterId))
            .ReturnsAsync(new TeamMember { Status = MemberStatus.Active, Role = Roles.TeamMember });

        var act = () => _handler.Handle(new SendInviteCommand(team.Id, Guid.NewGuid(), inviterId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenTargetAlreadyMember_ThrowsConflictException()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var inviterId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetAsync(team.Id, inviterId))
            .ReturnsAsync(new TeamMember { Status = MemberStatus.Active, Role = Roles.TeamManager });
        _memberRepo.Setup(r => r.GetAsync(team.Id, targetId))
            .ReturnsAsync(new TeamMember { Status = MemberStatus.Active });

        var act = () => _handler.Handle(new SendInviteCommand(team.Id, targetId, inviterId), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenInviteAlreadySent_ThrowsConflictException()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var inviterId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetAsync(team.Id, inviterId))
            .ReturnsAsync(new TeamMember { Status = MemberStatus.Active, Role = Roles.TeamManager });
        _memberRepo.Setup(r => r.GetAsync(team.Id, targetId)).ReturnsAsync((TeamMember?)null);
        _joinRequestRepo.Setup(r => r.GetPendingInviteAsync(team.Id, targetId))
            .ReturnsAsync(new TeamJoinRequest());

        var act = () => _handler.Handle(new SendInviteCommand(team.Id, targetId, inviterId), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenValid_CreatesInviteAndNotifiesTarget()
    {
        var team = new Team { Id = Guid.NewGuid(), Name = "Team" };
        var inviterId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _memberRepo.Setup(r => r.GetAsync(team.Id, inviterId))
            .ReturnsAsync(new TeamMember { Status = MemberStatus.Active, Role = Roles.TeamManager });
        _memberRepo.Setup(r => r.GetAsync(team.Id, targetId)).ReturnsAsync((TeamMember?)null);
        _joinRequestRepo.Setup(r => r.GetPendingInviteAsync(team.Id, targetId)).ReturnsAsync((TeamJoinRequest?)null);

        await _handler.Handle(new SendInviteCommand(team.Id, targetId, inviterId), CancellationToken.None);

        _joinRequestRepo.Verify(r => r.AddAsync(It.Is<TeamJoinRequest>(jr =>
            jr.IsInvite && jr.UserId == targetId && jr.InvitedByUserId == inviterId)), Times.Once);
        _notificationService.Verify(n => n.SendAsync(targetId, It.IsAny<string>(), It.IsAny<string>(),
            NotificationType.TeamInviteReceived, It.IsAny<CancellationToken>()), Times.Once);
    }
}
