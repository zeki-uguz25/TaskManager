using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class TeamMemberRepository : ITeamMemberRepository
{
    private readonly AppDbContext _context;

    public TeamMemberRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TeamMember?> GetAsync(Guid teamId, Guid userId)
    {
        return await _context.TeamMembers.FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId);
    }

    public async Task<IEnumerable<TeamMember>> GetByTeamIdAsync(Guid teamId)
    {
        return await _context.TeamMembers.Where(m => m.TeamId == teamId && m.Status == MemberStatus.Active).ToListAsync();
    }

    public async Task<IEnumerable<TeamMember>> GetManagersByTeamIdAsync(Guid teamId)
    {
        return await _context.TeamMembers
            .Where(m => m.TeamId == teamId && m.Status == MemberStatus.Active
                && (m.Role == Roles.TeamManager || m.Role == Roles.TeamModerator))
            .ToListAsync();
    }

    public async Task AddAsync(TeamMember member)
    {
        await _context.TeamMembers.AddAsync(member);
    }

    public void Update(TeamMember member)
    {
        _context.TeamMembers.Update(member);
    }

    public void Remove(TeamMember member)
    {
        _context.TeamMembers.Remove(member);
    }

    public async Task<bool> IsManagerAsync(Guid teamId, Guid userId)
    {
        return await _context.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.UserId == userId && m.Role == Roles.TeamManager && m.Status == MemberStatus.Active);
    }

    public async Task<bool> IsMemberAsync(Guid teamId, Guid userId)
    {
        return await _context.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.UserId == userId && m.Status == MemberStatus.Active);
    }

    public async Task<IEnumerable<TeamMember>> GetActiveByUserIdAsync(Guid userId)
    {
        return await _context.TeamMembers
            .Where(m => m.UserId == userId && m.Status == MemberStatus.Active)
            .ToListAsync();
    }
}
