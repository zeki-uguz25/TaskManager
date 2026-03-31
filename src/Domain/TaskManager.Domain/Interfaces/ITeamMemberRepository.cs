using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface ITeamMemberRepository
{
    Task<TeamMember?> GetAsync(Guid teamId, Guid userId);
    Task<IEnumerable<TeamMember>> GetByTeamIdAsync(Guid teamId);
    Task<IEnumerable<TeamMember>> GetManagersByTeamIdAsync(Guid teamId);
    Task AddAsync(TeamMember member);
    void Update(TeamMember member);
    void Remove(TeamMember member);
    Task<bool> IsManagerAsync(Guid teamId, Guid userId);
    Task<bool> IsMemberAsync(Guid teamId, Guid userId);
    Task<IEnumerable<TeamMember>> GetActiveByUserIdAsync(Guid userId);
}
