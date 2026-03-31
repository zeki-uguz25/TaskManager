using FluentValidation;
using MediatR;
using TaskManager.Service.Auth.Resources;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Auth.Commands;

public class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}

public class ForgotPasswordCommand : IRequest<ForgotPasswordResponse>
{
    public string Email { get; set; }

    public ForgotPasswordCommand(string email)
    {
        Email = email;
    }
}

public class ForgotPasswordResponse
{
    public string PasswordResetToken { get; set; } = string.Empty;

    public ForgotPasswordResponse(string passwordResetToken)
    {
        PasswordResetToken = passwordResetToken;
    }
}

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(_ => ValidationMessages.Email_Required)
            .EmailAddress().WithMessage(_ => ValidationMessages.Email_Invalid);
    }
}

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, ForgotPasswordResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;

    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        ITokenService tokenService,
        IEmailService emailService,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
    }

    public async Task<ForgotPasswordResponse> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        (user == null).IfTrueThrow(() => new NotFoundException(SharedResource.User_NotFound));

        var resetToken = _tokenService.GeneratePasswordResetToken();

        user!.PasswordResetToken = resetToken;
        user.PasswordResetTokenExpiresAt = DateTime.UtcNow.AddHours(1);

        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await _emailService.SendAsync(
                user.Email,
                "Şifre Sıfırlama",
                $"<p>Merhaba,</p><p>Şifre sıfırlama tokenınız: <b>{resetToken}</b></p><p>Bu token 1 saat geçerlidir.</p>",
                cancellationToken);
        }
        catch { }

        return new ForgotPasswordResponse(resetToken);
    }
}
