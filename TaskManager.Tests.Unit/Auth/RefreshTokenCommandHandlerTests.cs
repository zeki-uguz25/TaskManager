using FluentAssertions;
using Moq;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Auth.Commands;

namespace TaskManager.Tests.Unit.Auth;

public class RefreshTokenCommandHandlerTests
{
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly RefreshTokenCommandHandler _handler;

    public RefreshTokenCommandHandlerTests()
    {
        _handler = new RefreshTokenCommandHandler(
            _refreshTokenRepo.Object,
            _userRepo.Object,
            _userRoleRepo.Object,
            _tokenService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTokenNotFound_ThrowsValidationException()
    {
        _refreshTokenRepo.Setup(r => r.GetByTokenAsync(It.IsAny<string>())).ReturnsAsync((RefreshToken?)null);

        var act = () => _handler.Handle(new RefreshTokenCommand("invalid"), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenTokenRevoked_ThrowsValidationException()
    {
        var token = new RefreshToken { Token = "t", IsRevoked = true, ExpiresAt = DateTime.UtcNow.AddDays(1) };
        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("t")).ReturnsAsync(token);

        var act = () => _handler.Handle(new RefreshTokenCommand("t"), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenTokenExpired_ThrowsValidationException()
    {
        var token = new RefreshToken { Token = "t", IsRevoked = false, ExpiresAt = DateTime.UtcNow.AddDays(-1) };
        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("t")).ReturnsAsync(token);

        var act = () => _handler.Handle(new RefreshTokenCommand("t"), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenValid_RevokesOldAndIssuesNewTokens()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), FullName = "U", Email = "u@t.com" };
        var token = new RefreshToken { Token = "old", IsRevoked = false, ExpiresAt = DateTime.UtcNow.AddDays(1), UserId = user.Id };

        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("old")).ReturnsAsync(token);
        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(user.Id)).ReturnsAsync(new List<string>());
        _tokenService.Setup(t => t.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>())).Returns("new-access");
        _tokenService.Setup(t => t.GenerateRefreshToken()).Returns("new-refresh");

        var result = await _handler.Handle(new RefreshTokenCommand("old"), CancellationToken.None);

        token.IsRevoked.Should().BeTrue();
        result.AccessToken.Should().Be("new-access");
        result.RefreshToken.Should().Be("new-refresh");
        _refreshTokenRepo.Verify(r => r.AddAsync(It.IsAny<RefreshToken>()), Times.Once);
    }
}
