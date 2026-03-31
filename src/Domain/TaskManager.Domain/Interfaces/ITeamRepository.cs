using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface ITeamRepository
{
    Task<Team?> GetByIdAsync(Guid id);
    Task<Team?> GetByCodeAsync(string code);
    Task<IEnumerable<Team>> GetTeamsByUserIdAsync(Guid userId);
    Task AddAsync(Team team);
    void Update(Team team);
    Task<bool> ExistsByNameAsync(string name);
    Task<IEnumerable<Team>> GetAllAsync();
    Task<IEnumerable<Team>> SearchByNameAsync(string name);
}
