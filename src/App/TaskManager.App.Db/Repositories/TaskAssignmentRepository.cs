using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class TaskAssignmentRepository : ITaskAssignmentRepository
{
    private readonly AppDbContext _context;

    public TaskAssignmentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TaskAssignment?> GetAsync(Guid taskId, Guid userId)
    {
        return await _context.TaskAssignments.FirstOrDefaultAsync(a => a.TaskId == taskId && a.UserId == userId);
    }

    public async Task<IEnumerable<TaskAssignment>> GetByTaskIdAsync(Guid taskId)
    {
        return await _context.TaskAssignments.Where(a => a.TaskId == taskId).ToListAsync();
    }

    public async Task AddAsync(TaskAssignment assignment)
    {
        await _context.TaskAssignments.AddAsync(assignment);
    }

    public void Update(TaskAssignment assignment)
    {
        _context.TaskAssignments.Update(assignment);
    }

    public void Remove(TaskAssignment assignment)
    {
        _context.TaskAssignments.Remove(assignment);
    }

    public async Task<bool> IsAssignedAsync(Guid taskId, Guid userId)
    {
        return await _context.TaskAssignments.AnyAsync(a => a.TaskId == taskId && a.UserId == userId);
    }
}
