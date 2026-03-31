using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Auth.Commands;

namespace TaskManager.Tests.Unit.Auth;

public class LogoutCommandHandlerTests
{
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly LogoutCommandHandler _handler;

    public LogoutCommandHandlerTests()
    {
        _handler = new LogoutCommandHandler(_refreshTokenRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTokenNotFound_ThrowsNotFoundException()
    {
        _refreshTokenRepo.Setup(r => r.GetByTokenAsync(It.IsAny<string>())).ReturnsAsync((RefreshToken?)null);

        var act = () => _handler.Handle(new LogoutCommand("invalid-token"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenTokenValid_RevokesToken()
    {
        var token = new RefreshToken { Token = "valid", IsRevoked = false };
        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("valid")).ReturnsAsync(token);

        await _handler.Handle(new LogoutCommand("valid"), CancellationToken.None);

        token.IsRevoked.Should().BeTrue();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenTokenAlreadyRevoked_DoesNotSave()
    {
        var token = new RefreshToken { Token = "revoked", IsRevoked = true };
        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("revoked")).ReturnsAsync(token);

        await _handler.Handle(new LogoutCommand("revoked"), CancellationToken.None);

        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
