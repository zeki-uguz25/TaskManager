using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class TeamRepository : ITeamRepository
{
    private readonly AppDbContext _context;

    public TeamRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Team?> GetByIdAsync(Guid id)
    {
        return await _context.Teams.FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<Team?> GetByCodeAsync(string code)
    {
        return await _context.Teams.FirstOrDefaultAsync(t => t.Code == code);
    }

    public async Task<IEnumerable<Team>> GetTeamsByUserIdAsync(Guid userId)
    {
        return await _context.TeamMembers
            .Where(m => m.UserId == userId && m.Status == MemberStatus.Active)
            .Select(m => m.Team)
            .ToListAsync();
    }

    public async Task AddAsync(Team team)
    {
        await _context.Teams.AddAsync(team);
    }

    public void Update(Team team)
    {
        _context.Teams.Update(team);
    }

    public async Task<bool> ExistsByNameAsync(string name)
    {
        return await _context.Teams.AnyAsync(t => t.Name == name);
    }

    public async Task<IEnumerable<Team>> GetAllAsync()
    {
        return await _context.Teams.Where(t => t.IsActive).ToListAsync();
    }

    public async Task<IEnumerable<Team>> SearchByNameAsync(string name)
    {
        return await _context.Teams
            .Where(t => t.IsActive && t.Name.ToLower().Contains(name.ToLower()))
            .ToListAsync();
    }
}
