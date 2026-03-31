using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.User.Commands;

namespace TaskManager.Tests.Unit.User;

public class DeleteUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly DeleteUserCommandHandler _handler;

    public DeleteUserCommandHandlerTests()
    {
        _handler = new DeleteUserCommandHandler(_userRepo.Object, _userRoleRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenSelf_DeletesOwnAccount()
    {
        var userId = Guid.NewGuid();
        var user = new Domain.Entities.User { Id = userId };
        _userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);

        await _handler.Handle(new DeleteUserCommand(userId, userId), CancellationToken.None);

        _userRepo.Verify(r => r.Remove(user), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNotAdminDeletingOther_ThrowsForbiddenException()
    {
        var targetId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();

        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(requesterId)).ReturnsAsync(new List<string> { "Member" });

        var act = () => _handler.Handle(new DeleteUserCommand(targetId, requesterId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenAdminDeletingOther_DeletesUser()
    {
        var targetId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var user = new Domain.Entities.User { Id = targetId };

        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });
        _userRepo.Setup(r => r.GetByIdAsync(targetId)).ReturnsAsync(user);

        await _handler.Handle(new DeleteUserCommand(targetId, adminId), CancellationToken.None);

        _userRepo.Verify(r => r.Remove(user), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ThrowsNotFoundException()
    {
        var userId = Guid.NewGuid();
        _userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync((Domain.Entities.User?)null);

        var act = () => _handler.Handle(new DeleteUserCommand(userId, userId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
