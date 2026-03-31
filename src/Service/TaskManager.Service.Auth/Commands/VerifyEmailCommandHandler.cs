using FluentValidation;
using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Service.Auth.Resources;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;
using ValidationException = TaskManager.Core.Exception.ValidationException;

namespace TaskManager.Service.Auth.Commands;

public class VerifyEmailRequest
{
    public string Token { get; set; } = string.Empty;
}

public class VerifyEmailCommand : IRequest
{
    public string Token { get; set; }

    public VerifyEmailCommand(string token)
    {
        Token = token;
    }
}

public class VerifyEmailCommandValidator : AbstractValidator<VerifyEmailCommand>
{
    public VerifyEmailCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage(_ => ValidationMessages.VerificationToken_Required);
    }
}

public class VerifyEmailCommandHandler : IRequestHandler<VerifyEmailCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public VerifyEmailCommandHandler(IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailVerificationTokenAsync(request.Token);
        (user is null).IfTrueThrow(() => new NotFoundException(SharedResource.Auth_InvalidVerificationToken));

        user!.IsEmailVerified.IfTrueThrow(() => new ConflictException(SharedResource.Auth_EmailAlreadyVerified));

        (user.EmailVerificationTokenExpiresAt < DateTime.UtcNow)
            .IfTrueThrow(() => new ValidationException(SharedResource.Auth_ExpiredVerificationToken));

        user.IsEmailVerified = true;
        user.EmailVerificationToken = null;
        user.EmailVerificationTokenExpiresAt = null;

        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
