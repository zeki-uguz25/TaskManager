using FluentValidation;
using MediatR;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Auth.Resources;

namespace TaskManager.Service.Auth.Commands;

public class RegisterRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RegisterCommand : IRequest<RegisterResponse>
{
    public string FullName { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }

    public RegisterCommand(string fullName, string email, string password)
    {
        FullName = fullName;
        Email = email;
        Password = password;
    }
}

public class RegisterResponse
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string EmailVerificationToken { get; set; } = string.Empty;

    public RegisterResponse(Guid id, string fullName, string email, string emailVerificationToken)
    {
        Id = id;
        FullName = fullName;
        Email = email;
        EmailVerificationToken = emailVerificationToken;
    }
}

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage(_ => ValidationMessages.FullName_Required)
            .MaximumLength(100).WithMessage(_ => ValidationMessages.FullName_MaxLength);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(_ => ValidationMessages.Email_Required)
            .EmailAddress().WithMessage(_ => ValidationMessages.Email_Invalid);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(_ => ValidationMessages.Password_Required)
            .MinimumLength(6).WithMessage(_ => ValidationMessages.Password_MinLength);
    }
}

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, RegisterResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly ITokenService _tokenService;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;

    public RegisterCommandHandler(
        IUserRepository userRepository,
        IUserRoleRepository userRoleRepository,
        IRoleRepository roleRepository,
        ITokenService tokenService,
        IEmailService emailService,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _userRoleRepository = userRoleRepository;
        _roleRepository = roleRepository;
        _tokenService = tokenService;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
    }

    public async Task<RegisterResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var emailExists = await _userRepository.ExistsByEmailAsync(request.Email);
        emailExists.IfTrueThrow(() => new ConflictException(SharedResource.Auth_EmailAlreadyExists));

        var verificationToken = _tokenService.GenerateEmailVerificationToken();

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email.ToLower(),
            PasswordHash = _tokenService.HashPassword(request.Password),
            IsEmailVerified = true,
            EmailVerificationToken = verificationToken,
            EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddDays(1)
        };

        await _userRepository.AddAsync(user);

        var memberRole = await _roleRepository.GetByCodeAsync(Roles.Member.ToString());
        if (memberRole is not null)
        {
            await _userRoleRepository.AddAsync(new UserRole
            {
                UserId = user.Id,
                RoleId = memberRole.Id
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await _emailService.SendAsync(
                user.Email,
                "TaskManager'a Hoş Geldiniz",
                $"<p>Merhaba {user.FullName},</p><p>Hesabınız başarıyla oluşturuldu.</p><p>E-posta doğrulama tokenınız: <b>{verificationToken}</b></p>",
                cancellationToken);
        }
        catch { /* Email gönderilemese de kayıt tamamlanır */ }

        return new RegisterResponse(user.Id, user.FullName, user.Email, verificationToken);
    }
}
