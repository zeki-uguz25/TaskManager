using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.User.Commands;

namespace TaskManager.Tests.Unit.User;

public class UnbanUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UnbanUserCommandHandler _handler;

    public UnbanUserCommandHandlerTests()
    {
        _handler = new UnbanUserCommandHandler(_userRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Domain.Entities.User?)null);

        var act = () => _handler.Handle(new UnbanUserCommand(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNotBanned_ThrowsConflictException()
    {
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), IsBanned = false };
        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var act = () => _handler.Handle(new UnbanUserCommand(user.Id), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenValid_UnbansUser()
    {
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), IsBanned = true, BannedUntil = DateTime.UtcNow.AddDays(7) };
        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        await _handler.Handle(new UnbanUserCommand(user.Id), CancellationToken.None);

        user.IsBanned.Should().BeFalse();
        user.BannedUntil.Should().BeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
