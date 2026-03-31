using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class TeamJoinRequestRepository : ITeamJoinRequestRepository
{
    private readonly AppDbContext _context;

    public TeamJoinRequestRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TeamJoinRequest?> GetByIdAsync(Guid id)
    {
        return await _context.TeamJoinRequests.FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<TeamJoinRequest?> GetPendingRequestAsync(Guid teamId, Guid userId)
    {
        return await _context.TeamJoinRequests
            .FirstOrDefaultAsync(r => r.TeamId == teamId && r.UserId == userId && r.Status == JoinRequestStatus.Pending);
    }

    public async Task<IEnumerable<TeamJoinRequest>> GetPendingByTeamIdAsync(Guid teamId)
    {
        return await _context.TeamJoinRequests
            .Where(r => r.TeamId == teamId && r.Status == JoinRequestStatus.Pending && !r.IsInvite)
            .ToListAsync();
    }

    public async Task<IEnumerable<TeamJoinRequest>> GetPendingInvitesByUserIdAsync(Guid userId)
    {
        return await _context.TeamJoinRequests
            .Include(r => r.Team)
            .Where(r => r.UserId == userId && r.Status == JoinRequestStatus.Pending && r.IsInvite)
            .ToListAsync();
    }

    public async Task<TeamJoinRequest?> GetPendingInviteAsync(Guid teamId, Guid userId)
    {
        return await _context.TeamJoinRequests
            .FirstOrDefaultAsync(r => r.TeamId == teamId && r.UserId == userId && r.Status == JoinRequestStatus.Pending && r.IsInvite);
    }

    public async Task AddAsync(TeamJoinRequest request)
    {
        await _context.TeamJoinRequests.AddAsync(request);
    }

    public void Update(TeamJoinRequest request)
    {
        _context.TeamJoinRequests.Update(request);
    }

    public void Remove(TeamJoinRequest request)
    {
        _context.TeamJoinRequests.Remove(request);
    }

    public async Task DeleteExpiredAsync()
    {
        var expiredRequests = await _context.TeamJoinRequests
            .Where(r => r.Status == JoinRequestStatus.Pending && r.ExpiresAt < DateTime.UtcNow)
            .ToListAsync();

        _context.TeamJoinRequests.RemoveRange(expiredRequests);
    }
}
