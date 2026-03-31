using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class TaskRepository : ITaskRepository
{
    private readonly AppDbContext _context;

    public TaskRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TaskItem?> GetByIdAsync(Guid id)
    {
        return await _context.Tasks.FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<TaskItem?> GetByIdWithDetailsAsync(Guid id)
    {
        return await _context.Tasks
            .Include(t => t.Assignments)
            .Include(t => t.Applications)
            .Include(t => t.SubTasks)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<IEnumerable<TaskItem>> GetByTeamIdAsync(Guid teamId)
    {
        return await _context.Tasks
            .Where(t => t.TeamId == teamId)
            .Include(t => t.Assignments)
            .ToListAsync();
    }

    public async Task<IEnumerable<TaskItem>> GetByAssignedUserAsync(Guid userId)
    {
        return await _context.Tasks
            .Where(t => t.CreatedByUserId == userId || t.Assignments.Any(a => a.UserId == userId))
            .Include(t => t.Assignments)
            .ToListAsync();
    }

    public async Task AddAsync(TaskItem task)
    {
        await _context.Tasks.AddAsync(task);
    }

    public void Update(TaskItem task)
    {
        _context.Tasks.Update(task);
    }

    public void SoftDelete(TaskItem task)
    {
        task.IsDeleted = true;
        _context.Tasks.Update(task);
    }
}
