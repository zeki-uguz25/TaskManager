using FluentValidation;
using MediatR;
using TaskManager.Service.Auth.Resources;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;
using ValidationException = TaskManager.Core.Exception.ValidationException;

namespace TaskManager.Service.Auth.Commands;

public class ResetPasswordRequest
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class ResetPasswordCommand : IRequest
{
    public string Token { get; set; }
    public string NewPassword { get; set; }

    public ResetPasswordCommand(string token, string newPassword)
    {
        Token = token;
        NewPassword = newPassword;
    }
}

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage(_ => ValidationMessages.Token_Required);

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage(_ => ValidationMessages.NewPassword_Required)
            .MinimumLength(6).WithMessage(_ => ValidationMessages.Password_MinLength);
    }
}

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;

    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        ITokenService tokenService,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByPasswordResetTokenAsync(request.Token);
        (user is null).IfTrueThrow(() => new NotFoundException(SharedResource.Auth_InvalidPasswordResetToken));

        (user!.PasswordResetTokenExpiresAt < DateTime.UtcNow)
            .IfTrueThrow(() => new ValidationException(SharedResource.Auth_ExpiredPasswordResetToken));

        user.PasswordHash = _tokenService.HashPassword(request.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiresAt = null;

        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
