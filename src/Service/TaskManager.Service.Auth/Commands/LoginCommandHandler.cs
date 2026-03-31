using FluentValidation;
using MediatR;
using TaskManager.Service.Auth.Resources;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using ValidationException = TaskManager.Core.Exception.ValidationException;

namespace TaskManager.Service.Auth.Commands;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginCommand : IRequest<LoginResponse>
{
    public string Email { get; set; }
    public string Password { get; set; }

    public LoginCommand(string email, string password)
    {
        Email = email;
        Password = password;
    }
}

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public LoginResponse(string accessToken, string refreshToken, Guid userId, string fullName, string email)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        UserId = userId;
        FullName = fullName;
        Email = email;
    }
}

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(_ => ValidationMessages.Email_Required)
            .EmailAddress().WithMessage(_ => ValidationMessages.Email_Invalid);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(_ => ValidationMessages.Password_Required);
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IUserRoleRepository userRoleRepository,
        IRefreshTokenRepository refreshTokenRepository,
        ITokenService tokenService,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _userRoleRepository = userRoleRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        (user is null).IfTrueThrow(() => new NotFoundException(SharedResource.User_NotFound));

        (!_tokenService.VerifyPassword(request.Password, user!.PasswordHash))
            .IfTrueThrow(() => new ValidationException(SharedResource.Auth_InvalidCredentials));

        (user.IsBanned && (user.BannedUntil is null || user.BannedUntil > DateTime.UtcNow))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Auth_UserBanned));

        (!user.IsEmailVerified)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Auth_EmailNotVerified));

        var roles = await _userRoleRepository.GetRoleCodesForUserAsync(user.Id);
        var accessToken = _tokenService.GenerateAccessToken(user, roles);
        var refreshToken = _tokenService.GenerateRefreshToken();

        await _refreshTokenRepository.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoginResponse(accessToken, refreshToken, user.Id, user.FullName, user.Email);
    }
}
