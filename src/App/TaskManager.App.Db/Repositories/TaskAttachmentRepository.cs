using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class TaskAttachmentRepository : ITaskAttachmentRepository
{
    private readonly AppDbContext _context;

    public TaskAttachmentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TaskAttachment?> GetByIdAsync(Guid id)
    {
        return await _context.TaskAttachments.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<IEnumerable<TaskAttachment>> GetByTaskIdAsync(Guid taskId)
    {
        return await _context.TaskAttachments
            .Where(a => a.TaskId == taskId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(TaskAttachment attachment)
    {
        await _context.TaskAttachments.AddAsync(attachment);
    }

    public void SoftDelete(TaskAttachment attachment)
    {
        attachment.IsDeleted = true;
        _context.TaskAttachments.Update(attachment);
    }
}
