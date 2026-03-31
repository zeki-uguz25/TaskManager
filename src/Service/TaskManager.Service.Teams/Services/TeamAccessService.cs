using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Services;

public class TeamAccessService : ITeamAccessService
{
    private readonly ITeamMemberRepository _memberRepository;

    public TeamAccessService(ITeamMemberRepository memberRepository)
    {
        _memberRepository = memberRepository;
    }

    public async Task<bool> IsActiveMemberAsync(Guid teamId, Guid userId)
    {
        return await _memberRepository.IsMemberAsync(teamId, userId);
    }

    public async Task<bool> IsManagerAsync(Guid teamId, Guid userId)
    {
        return await _memberRepository.IsManagerAsync(teamId, userId);
    }

    public async Task<Roles?> GetMemberRoleAsync(Guid teamId, Guid userId)
    {
        var member = await _memberRepository.GetAsync(teamId, userId);
        if (member is null || member.Status != MemberStatus.Active)
            return null;
        return member.Role;
    }
}
