using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class ManagerVoteRepository : IManagerVoteRepository
{
    private readonly AppDbContext _context;

    public ManagerVoteRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ManagerVote?> GetByIdAsync(Guid id)
    {
        return await _context.ManagerVotes.Include(v => v.Votes).FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<ManagerVote?> GetActiveVoteForManagerAsync(Guid teamId, Guid targetManagerId)
    {
        return await _context.ManagerVotes
            .FirstOrDefaultAsync(v => v.TeamId == teamId && v.TargetManagerId == targetManagerId && v.Status == VoteStatus.InProgress);
    }

    public async Task AddAsync(ManagerVote vote)
    {
        await _context.ManagerVotes.AddAsync(vote);
    }

    public void Update(ManagerVote vote)
    {
        _context.ManagerVotes.Update(vote);
    }
}
