using FluentAssertions;
using Moq;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Auth.Commands;

namespace TaskManager.Tests.Unit.Auth;

public class LoginCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepo = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
        _handler = new LoginCommandHandler(
            _userRepo.Object,
            _userRoleRepo.Object,
            _refreshTokenRepo.Object,
            _tokenService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((TaskManager.Domain.Entities.User?)null);

        var act = () => _handler.Handle(new LoginCommand("noone@test.com", "pass"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenInvalidPassword_ThrowsValidationException()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), Email = "u@t.com", PasswordHash = "hash", IsEmailVerified = true };
        _userRepo.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _tokenService.Setup(t => t.VerifyPassword("wrong", user.PasswordHash)).Returns(false);

        var act = () => _handler.Handle(new LoginCommand(user.Email, "wrong"), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenUserBanned_ThrowsForbiddenException()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), Email = "u@t.com", PasswordHash = "hash", IsBanned = true, BannedUntil = null, IsEmailVerified = true };
        _userRepo.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _tokenService.Setup(t => t.VerifyPassword(It.IsAny<string>(), user.PasswordHash)).Returns(true);

        var act = () => _handler.Handle(new LoginCommand(user.Email, "pass"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenEmailNotVerified_ThrowsForbiddenException()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), Email = "u@t.com", PasswordHash = "hash", IsBanned = false, IsEmailVerified = false };
        _userRepo.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _tokenService.Setup(t => t.VerifyPassword(It.IsAny<string>(), user.PasswordHash)).Returns(true);

        var act = () => _handler.Handle(new LoginCommand(user.Email, "pass"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenValid_ReturnsTokens()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), FullName = "User", Email = "u@t.com", PasswordHash = "hash", IsBanned = false, IsEmailVerified = true };
        _userRepo.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _tokenService.Setup(t => t.VerifyPassword(It.IsAny<string>(), user.PasswordHash)).Returns(true);
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(user.Id)).ReturnsAsync(new List<string> { "Member" });
        _tokenService.Setup(t => t.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>())).Returns("access-token");
        _tokenService.Setup(t => t.GenerateRefreshToken()).Returns("refresh-token");

        var result = await _handler.Handle(new LoginCommand(user.Email, "pass"), CancellationToken.None);

        result.AccessToken.Should().Be("access-token");
        result.RefreshToken.Should().Be("refresh-token");
        result.UserId.Should().Be(user.Id);
        _refreshTokenRepo.Verify(r => r.AddAsync(It.IsAny<RefreshToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
