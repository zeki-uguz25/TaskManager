using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class MessageRepository : IMessageRepository
{
    private readonly AppDbContext _context;

    public MessageRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Message>> GetByChannelIdAsync(Guid channelId, int page, int pageSize)
    {
        return await _context.Messages
            .Where(m => m.ChannelId == channelId)
            .Include(m => m.Receivers)
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task AddAsync(Message message)
    {
        await _context.Messages.AddAsync(message);
    }

    public async Task AddReceiverAsync(MessageReceiver receiver)
    {
        await _context.MessageReceivers.AddAsync(receiver);
    }

    public async Task MarkAsReadAsync(Guid channelId, Guid userId)
    {
        var unread = await _context.MessageReceivers
            .Where(r => r.Message.ChannelId == channelId && r.UserId == userId && !r.IsRead)
            .ToListAsync();

        foreach (var r in unread)
        {
            r.IsRead = true;
            r.ReadAt = DateTime.UtcNow;
        }
    }
}
