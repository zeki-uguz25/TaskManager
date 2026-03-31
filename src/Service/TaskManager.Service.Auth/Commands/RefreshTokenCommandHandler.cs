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

public class RefreshTokenRequest
{
    public string Token { get; set; } = string.Empty;
}

public class RefreshTokenCommand : IRequest<RefreshTokenResponse>
{
    public string Token { get; set; }

    public RefreshTokenCommand(string token)
    {
        Token = token;
    }
}

public class RefreshTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;

    public RefreshTokenResponse(string accessToken, string refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
    }
}

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage(_ => ValidationMessages.RefreshToken_Required);
    }
}

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, RefreshTokenResponse>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;

    public RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        IUserRoleRepository userRoleRepository,
        ITokenService tokenService,
        IUnitOfWork unitOfWork)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _userRoleRepository = userRoleRepository;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<RefreshTokenResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var existing = await _refreshTokenRepository.GetByTokenAsync(request.Token);
        (existing is null).IfTrueThrow(() => new ValidationException(SharedResource.Auth_InvalidRefreshToken));

        existing!.IsRevoked.IfTrueThrow(() => new ValidationException(SharedResource.Auth_RevokedRefreshToken));

        (existing.ExpiresAt < DateTime.UtcNow)
            .IfTrueThrow(() => new ValidationException(SharedResource.Auth_ExpiredRefreshToken));

        var user = await _userRepository.GetByIdAsync(existing.UserId);
        (user is null).IfTrueThrow(() => new NotFoundException(SharedResource.User_NotFound));

        // Eski token'ı iptal et
        existing.IsRevoked = true;

        var roles = await _userRoleRepository.GetRoleCodesForUserAsync(user!.Id);
        var accessToken = _tokenService.GenerateAccessToken(user, roles);
        var newRefresh = _tokenService.GenerateRefreshToken();

        await _refreshTokenRepository.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            Token = newRefresh,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RefreshTokenResponse(accessToken, newRefresh);
    }
}
