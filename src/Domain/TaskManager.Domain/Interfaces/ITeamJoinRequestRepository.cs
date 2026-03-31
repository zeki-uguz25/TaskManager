using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface ITeamJoinRequestRepository
{
    Task<TeamJoinRequest?> GetByIdAsync(Guid id);
    Task<TeamJoinRequest?> GetPendingRequestAsync(Guid teamId, Guid userId);
    Task<IEnumerable<TeamJoinRequest>> GetPendingByTeamIdAsync(Guid teamId);
    Task<IEnumerable<TeamJoinRequest>> GetPendingInvitesByUserIdAsync(Guid userId);
    Task<TeamJoinRequest?> GetPendingInviteAsync(Guid teamId, Guid userId);
    Task AddAsync(TeamJoinRequest request);
    void Update(TeamJoinRequest request);
    void Remove(TeamJoinRequest request);
    Task DeleteExpiredAsync();
}
