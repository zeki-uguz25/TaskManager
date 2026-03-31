using FluentAssertions;
using Moq;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Auth.Commands;

namespace TaskManager.Tests.Unit.Auth;

public class RegisterCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly Mock<IRoleRepository> _roleRepo = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IEmailService> _emailService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly RegisterCommandHandler _handler;

    public RegisterCommandHandlerTests()
    {
        _emailService.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _handler = new RegisterCommandHandler(
            _userRepo.Object,
            _userRoleRepo.Object,
            _roleRepo.Object,
            _tokenService.Object,
            _emailService.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenEmailAlreadyExists_ThrowsConflictException()
    {
        _userRepo.Setup(r => r.ExistsByEmailAsync("test@example.com")).ReturnsAsync(true);

        var act = () => _handler.Handle(new RegisterCommand("Test User", "test@example.com", "password123"), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_WhenValid_CreatesUserAndReturnsResponse()
    {
        _userRepo.Setup(r => r.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _tokenService.Setup(t => t.GenerateEmailVerificationToken()).Returns("verify-token");
        _tokenService.Setup(t => t.HashPassword(It.IsAny<string>())).Returns("hashed");
        _roleRepo.Setup(r => r.GetByCodeAsync(Roles.Member.ToString())).ReturnsAsync(new Role { Id = Guid.NewGuid() });

        var result = await _handler.Handle(new RegisterCommand("Test User", "test@example.com", "password123"), CancellationToken.None);

        result.Email.Should().Be("test@example.com");
        result.FullName.Should().Be("Test User");
        result.EmailVerificationToken.Should().Be("verify-token");
        _userRepo.Verify(r => r.AddAsync(It.IsAny<TaskManager.Domain.Entities.User>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenValid_AssignsMemberRole()
    {
        var memberRole = new Role { Id = Guid.NewGuid(), Code = Roles.Member.ToString() };
        _userRepo.Setup(r => r.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _tokenService.Setup(t => t.GenerateEmailVerificationToken()).Returns("token");
        _tokenService.Setup(t => t.HashPassword(It.IsAny<string>())).Returns("hash");
        _roleRepo.Setup(r => r.GetByCodeAsync(Roles.Member.ToString())).ReturnsAsync(memberRole);

        await _handler.Handle(new RegisterCommand("User", "user@test.com", "pass123"), CancellationToken.None);

        _userRoleRepo.Verify(r => r.AddAsync(It.Is<UserRole>(ur => ur.RoleId == memberRole.Id)), Times.Once);
    }
}
