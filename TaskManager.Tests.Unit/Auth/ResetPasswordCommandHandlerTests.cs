using FluentAssertions;
using Moq;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Auth.Commands;

namespace TaskManager.Tests.Unit.Auth;

public class ResetPasswordCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ResetPasswordCommandHandler _handler;

    public ResetPasswordCommandHandlerTests()
    {
        _handler = new ResetPasswordCommandHandler(_userRepo.Object, _tokenService.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTokenInvalid_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByPasswordResetTokenAsync(It.IsAny<string>())).ReturnsAsync((TaskManager.Domain.Entities.User?)null);

        var act = () => _handler.Handle(new ResetPasswordCommand("bad-token", "newpass"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenTokenExpired_ThrowsValidationException()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), PasswordResetTokenExpiresAt = DateTime.UtcNow.AddHours(-1) };
        _userRepo.Setup(r => r.GetByPasswordResetTokenAsync(It.IsAny<string>())).ReturnsAsync(user);

        var act = () => _handler.Handle(new ResetPasswordCommand("token", "newpass"), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenValid_UpdatesPasswordAndClearsToken()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), PasswordResetToken = "token", PasswordResetTokenExpiresAt = DateTime.UtcNow.AddHours(1) };
        _userRepo.Setup(r => r.GetByPasswordResetTokenAsync("token")).ReturnsAsync(user);
        _tokenService.Setup(t => t.HashPassword("newpass")).Returns("hashed-new");

        await _handler.Handle(new ResetPasswordCommand("token", "newpass"), CancellationToken.None);

        user.PasswordHash.Should().Be("hashed-new");
        user.PasswordResetToken.Should().BeNull();
        user.PasswordResetTokenExpiresAt.Should().BeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
