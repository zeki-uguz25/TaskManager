using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface IPermanentBanRequestRepository
{
    Task<PermanentBanRequest?> GetByIdAsync(Guid id);
    Task<PermanentBanRequest?> GetPendingByTargetUserIdAsync(Guid targetUserId);
    Task<IEnumerable<PermanentBanRequest>> GetAllPendingAsync();
    Task AddAsync(PermanentBanRequest request);
    void Update(PermanentBanRequest request);
}
