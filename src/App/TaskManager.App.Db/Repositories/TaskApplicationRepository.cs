using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class TaskApplicationRepository : ITaskApplicationRepository
{
    private readonly AppDbContext _context;

    public TaskApplicationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TaskApplication?> GetByIdAsync(Guid id)
    {
        return await _context.TaskApplications.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<TaskApplication?> GetPendingAsync(Guid taskId, Guid userId)
    {
        return await _context.TaskApplications
            .FirstOrDefaultAsync(a => a.TaskId == taskId && a.UserId == userId && a.Status == Domain.Enums.ApplicationStatus.Pending);
    }

    public async Task<IEnumerable<TaskApplication>> GetByTaskIdAsync(Guid taskId)
    {
        return await _context.TaskApplications.Where(a => a.TaskId == taskId).ToListAsync();
    }

    public async Task AddAsync(TaskApplication application)
    {
        await _context.TaskApplications.AddAsync(application);
    }

    public void Update(TaskApplication application)
    {
        _context.TaskApplications.Update(application);
    }
}
