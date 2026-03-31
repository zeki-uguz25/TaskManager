using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface IRoleRepository
{
    Task<Role?> GetByCodeAsync(string code);
}
