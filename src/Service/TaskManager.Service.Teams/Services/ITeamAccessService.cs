using TaskManager.Domain.Enums;

namespace TaskManager.Service.Teams.Services;

public interface ITeamAccessService
{
    Task<bool> IsActiveMemberAsync(Guid teamId, Guid userId);
    Task<bool> IsManagerAsync(Guid teamId, Guid userId);
    Task<Roles?> GetMemberRoleAsync(Guid teamId, Guid userId);
}
