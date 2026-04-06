using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface IUserTeamPerformanceRepository
{
    Task<UserTeamPerformance?> GetAsync(Guid userId, Guid teamId);
    Task<List<UserTeamPerformance>> GetByTeamAsync(Guid teamId);
    Task AddAsync(UserTeamPerformance performance);
    void Update(UserTeamPerformance performance);
}
