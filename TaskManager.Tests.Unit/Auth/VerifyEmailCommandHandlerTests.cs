using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Auth.Commands;

namespace TaskManager.Tests.Unit.Auth;

public class VerifyEmailCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly VerifyEmailCommandHandler _handler;

    public VerifyEmailCommandHandlerTests()
    {
        _handler = new VerifyEmailCommandHandler(_userRepo.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTokenInvalid_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByEmailVerificationTokenAsync(It.IsAny<string>())).ReturnsAsync((TaskManager.Domain.Entities.User?)null);

        var act = () => _handler.Handle(new VerifyEmailCommand("bad-token"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyVerified_ThrowsConflictException()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), IsEmailVerified = true };
        _userRepo.Setup(r => r.GetByEmailVerificationTokenAsync(It.IsAny<string>())).ReturnsAsync(user);

        var act = () => _handler.Handle(new VerifyEmailCommand("token"), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenTokenExpired_ThrowsValidationException()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), IsEmailVerified = false, EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddDays(-1) };
        _userRepo.Setup(r => r.GetByEmailVerificationTokenAsync(It.IsAny<string>())).ReturnsAsync(user);

        var act = () => _handler.Handle(new VerifyEmailCommand("token"), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WhenValid_VerifiesEmailAndClearsToken()
    {
        var user = new TaskManager.Domain.Entities.User
        {
            Id = Guid.NewGuid(),
            IsEmailVerified = false,
            EmailVerificationToken = "token",
            EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddDays(1)
        };
        _userRepo.Setup(r => r.GetByEmailVerificationTokenAsync("token")).ReturnsAsync(user);

        await _handler.Handle(new VerifyEmailCommand("token"), CancellationToken.None);

        user.IsEmailVerified.Should().BeTrue();
        user.EmailVerificationToken.Should().BeNull();
        user.EmailVerificationTokenExpiresAt.Should().BeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
