using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface IUserRoleRepository
{
    Task AddAsync(UserRole userRole);
    Task<IEnumerable<string>> GetRoleCodesForUserAsync(Guid userId);
}
