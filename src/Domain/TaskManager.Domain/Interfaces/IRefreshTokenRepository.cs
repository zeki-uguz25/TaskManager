using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task AddAsync(RefreshToken refreshToken);
    Task RevokeAllForUserAsync(Guid userId);
}
