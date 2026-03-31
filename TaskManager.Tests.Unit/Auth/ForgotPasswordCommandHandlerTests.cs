using FluentAssertions;
using Moq;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Auth.Commands;

namespace TaskManager.Tests.Unit.Auth;

public class ForgotPasswordCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IEmailService> _emailService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly ForgotPasswordCommandHandler _handler;

    public ForgotPasswordCommandHandlerTests()
    {
        _emailService.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _handler = new ForgotPasswordCommandHandler(_userRepo.Object, _tokenService.Object, _emailService.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((TaskManager.Domain.Entities.User?)null);

        var act = () => _handler.Handle(new ForgotPasswordCommand("noone@test.com"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenValid_SetsResetTokenAndReturns()
    {
        var user = new TaskManager.Domain.Entities.User { Id = Guid.NewGuid(), Email = "u@t.com" };
        _userRepo.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _tokenService.Setup(t => t.GeneratePasswordResetToken()).Returns("reset-token");

        var result = await _handler.Handle(new ForgotPasswordCommand(user.Email), CancellationToken.None);

        user.PasswordResetToken.Should().Be("reset-token");
        user.PasswordResetTokenExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddHours(1), TimeSpan.FromSeconds(5));
        result.PasswordResetToken.Should().Be("reset-token");
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
