using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.User.Commands;

namespace TaskManager.Tests.Unit.User;

public class UpdateUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UpdateUserCommandHandler _handler;

    public UpdateUserCommandHandlerTests()
    {
        _handler = new UpdateUserCommandHandler(_userRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Domain.Entities.User?)null);

        var act = () => _handler.Handle(new UpdateUserCommand(Guid.NewGuid(), "New Name"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenValid_UpdatesFullName()
    {
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), FullName = "Old Name" };
        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        await _handler.Handle(new UpdateUserCommand(user.Id, "New Name"), CancellationToken.None);

        user.FullName.Should().Be("New Name");
        _userRepo.Verify(r => r.Update(user), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
