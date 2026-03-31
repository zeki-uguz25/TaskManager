using FluentValidation;
using MediatR;
using TaskManager.Service.Auth.Resources;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Auth.Commands;

public class LogoutRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class LogoutCommand : IRequest
{
    public string RefreshToken { get; set; }

    public LogoutCommand(string refreshToken)
    {
        RefreshToken = refreshToken;
    }
}

public class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage(_ => ValidationMessages.RefreshToken_Required);
    }
}

public class LogoutCommandHandler : IRequestHandler<LogoutCommand>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LogoutCommandHandler(IRefreshTokenRepository refreshTokenRepository, IUnitOfWork unitOfWork)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var token = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken);
        (token is null).IfTrueThrow(() => new NotFoundException(SharedResource.Auth_InvalidLogoutToken));

        if (!token!.IsRevoked)
        {
            token.IsRevoked = true;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
