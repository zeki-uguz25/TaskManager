using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class UserTeamPerformanceRepository : IUserTeamPerformanceRepository
{
    private readonly AppDbContext _context;

    public UserTeamPerformanceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<UserTeamPerformance?> GetAsync(Guid userId, Guid teamId)
        => await _context.UserTeamPerformances.FirstOrDefaultAsync(p => p.UserId == userId && p.TeamId == teamId);

    public async Task<List<UserTeamPerformance>> GetByTeamAsync(Guid teamId)
        => await _context.UserTeamPerformances.Where(p => p.TeamId == teamId).ToListAsync();

    public async Task AddAsync(UserTeamPerformance performance)
        => await _context.UserTeamPerformances.AddAsync(performance);

    public void Update(UserTeamPerformance performance)
        => _context.UserTeamPerformances.Update(performance);
}
