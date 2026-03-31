using TaskManager.Domain.Entities;

namespace TaskManager.Core.Authentication.Token;

public interface ITokenService
{
    string GenerateAccessToken(User user, IEnumerable<string> roles);
    string GenerateRefreshToken();
    string HashPassword(string password);
    bool   VerifyPassword(string password, string hash);
    string GenerateEmailVerificationToken();
    string GeneratePasswordResetToken();
}
