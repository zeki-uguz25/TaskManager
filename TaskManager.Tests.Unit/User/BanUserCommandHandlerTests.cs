using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.User.Commands;

namespace TaskManager.Tests.Unit.User;

public class BanUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly Mock<IPermanentBanRequestRepository> _banRequestRepo = new();
    private readonly Mock<ITeamMemberRepository> _teamMemberRepo = new();
    private readonly Mock<IEmailService> _emailService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly BanUserCommandHandler _handler;

    public BanUserCommandHandlerTests()
    {
        _teamMemberRepo.Setup(r => r.GetActiveByUserIdAsync(It.IsAny<Guid>())).ReturnsAsync(new List<TeamMember>());
        _emailService.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _handler = new BanUserCommandHandler(_userRepo.Object, _userRoleRepo.Object, _banRequestRepo.Object, _teamMemberRepo.Object, _emailService.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Domain.Entities.User?)null);

        var act = () => _handler.Handle(new BanUserCommand(Guid.NewGuid(), Guid.NewGuid(), BanDuration.SevenDays, null), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyBanned_ThrowsConflictException()
    {
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), IsBanned = true };
        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var act = () => _handler.Handle(new BanUserCommand(Guid.NewGuid(), user.Id, BanDuration.SevenDays, null), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenNoPermission_ThrowsForbiddenException()
    {
        var requesterId = Guid.NewGuid();
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), IsBanned = false };

        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(requesterId)).ReturnsAsync(new List<string> { "Member" });

        var act = () => _handler.Handle(new BanUserCommand(requesterId, user.Id, BanDuration.SevenDays, null), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenAdminTemporaryBan_BansUser()
    {
        var adminId = Guid.NewGuid();
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), IsBanned = false };

        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });

        await _handler.Handle(new BanUserCommand(adminId, user.Id, BanDuration.SevenDays, null), CancellationToken.None);

        user.IsBanned.Should().BeTrue();
        user.BannedUntil.Should().BeCloseTo(DateTime.UtcNow.AddDays(7), TimeSpan.FromSeconds(5));
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAdminPermanentBan_SetsBanWithNullExpiry()
    {
        var adminId = Guid.NewGuid();
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), IsBanned = false };

        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });

        await _handler.Handle(new BanUserCommand(adminId, user.Id, BanDuration.Permanent, null), CancellationToken.None);

        user.IsBanned.Should().BeTrue();
        user.BannedUntil.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenModeratorPermanentBan_CreatesBanRequest()
    {
        var modId = Guid.NewGuid();
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), IsBanned = false };

        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(modId)).ReturnsAsync(new List<string> { Roles.SystemModerator.ToString() });
        _banRequestRepo.Setup(r => r.GetPendingByTargetUserIdAsync(user.Id)).ReturnsAsync((PermanentBanRequest?)null);

        await _handler.Handle(new BanUserCommand(modId, user.Id, BanDuration.Permanent, "reason"), CancellationToken.None);

        _banRequestRepo.Verify(r => r.AddAsync(It.IsAny<PermanentBanRequest>()), Times.Once);
    }
}
