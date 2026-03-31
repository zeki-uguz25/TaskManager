using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.User.Commands;

namespace TaskManager.Tests.Unit.User;

public class ReviewPermanentBanRequestCommandHandlerTests
{
    private readonly Mock<IPermanentBanRequestRepository> _banRequestRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ReviewPermanentBanRequestCommandHandler _handler;

    public ReviewPermanentBanRequestCommandHandlerTests()
    {
        _handler = new ReviewPermanentBanRequestCommandHandler(
            _banRequestRepo.Object, _userRepo.Object, _userRoleRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenNotAdmin_ThrowsForbiddenException()
    {
        var adminId = Guid.NewGuid();
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { "Member" });

        var act = () => _handler.Handle(new ReviewPermanentBanRequestCommand(Guid.NewGuid(), adminId, true), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenRequestNotFound_ThrowsNotFoundException()
    {
        var adminId = Guid.NewGuid();
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });
        _banRequestRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((PermanentBanRequest?)null);

        var act = () => _handler.Handle(new ReviewPermanentBanRequestCommand(Guid.NewGuid(), adminId, true), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyReviewed_ThrowsConflictException()
    {
        var adminId = Guid.NewGuid();
        var banRequest = new PermanentBanRequest { Id = Guid.NewGuid(), Status = PermanentBanRequestStatus.Approved };

        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });
        _banRequestRepo.Setup(r => r.GetByIdAsync(banRequest.Id)).ReturnsAsync(banRequest);

        var act = () => _handler.Handle(new ReviewPermanentBanRequestCommand(banRequest.Id, adminId, true), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenApproved_PermanentlyBansUser()
    {
        var adminId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var banRequest = new PermanentBanRequest { Id = Guid.NewGuid(), TargetUserId = targetUserId, Status = PermanentBanRequestStatus.Pending };
        var user = new Domain.Entities.User { Id = targetUserId };

        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });
        _banRequestRepo.Setup(r => r.GetByIdAsync(banRequest.Id)).ReturnsAsync(banRequest);
        _userRepo.Setup(r => r.GetByIdAsync(targetUserId)).ReturnsAsync(user);

        await _handler.Handle(new ReviewPermanentBanRequestCommand(banRequest.Id, adminId, true), CancellationToken.None);

        banRequest.Status.Should().Be(PermanentBanRequestStatus.Approved);
        user.IsBanned.Should().BeTrue();
        user.BannedUntil.Should().BeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenRejected_Bans90Days()
    {
        var adminId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var banRequest = new PermanentBanRequest { Id = Guid.NewGuid(), TargetUserId = targetUserId, Status = PermanentBanRequestStatus.Pending };
        var user = new Domain.Entities.User { Id = targetUserId };

        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });
        _banRequestRepo.Setup(r => r.GetByIdAsync(banRequest.Id)).ReturnsAsync(banRequest);
        _userRepo.Setup(r => r.GetByIdAsync(targetUserId)).ReturnsAsync(user);

        await _handler.Handle(new ReviewPermanentBanRequestCommand(banRequest.Id, adminId, false), CancellationToken.None);

        banRequest.Status.Should().Be(PermanentBanRequestStatus.Rejected);
        user.IsBanned.Should().BeTrue();
        user.BannedUntil.Should().BeCloseTo(DateTime.UtcNow.AddDays(90), TimeSpan.FromSeconds(5));
    }
}
