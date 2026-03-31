using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface IManagerVoteRepository
{
    Task<ManagerVote?> GetByIdAsync(Guid id);
    Task<ManagerVote?> GetActiveVoteForManagerAsync(Guid teamId, Guid targetManagerId);
    Task AddAsync(ManagerVote vote);
    void Update(ManagerVote vote);
}
