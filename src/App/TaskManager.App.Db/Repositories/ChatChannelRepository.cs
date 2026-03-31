using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class ChatChannelRepository : IChatChannelRepository
{
    private readonly AppDbContext _context;

    public ChatChannelRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ChatChannel?> GetByIdAsync(Guid id)
    {
        return await _context.ChatChannels
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ChatChannel?> GetByIdWithMessagesAsync(Guid id)
    {
        return await _context.ChatChannels
            .Include(c => c.Participants)
            .Include(c => c.Messages)
                .ThenInclude(m => m.Receivers)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ChatChannel?> GetByTeamIdAsync(Guid teamId)
    {
        return await _context.ChatChannels
            .FirstOrDefaultAsync(c => c.TeamId == teamId && c.Type == ChannelType.Team);
    }

    public async Task<ChatChannel?> GetByTaskIdAsync(Guid taskId)
    {
        return await _context.ChatChannels
            .FirstOrDefaultAsync(c => c.TaskId == taskId && c.Type == ChannelType.Task);
    }

    public async Task<ChatChannel?> GetPrivateChannelAsync(Guid userA, Guid userB)
    {
        return await _context.ChatChannels
            .Include(c => c.Participants)
            .Where(c => c.Type == ChannelType.Private)
            .FirstOrDefaultAsync(c =>
                c.Participants.Any(p => p.UserId == userA) &&
                c.Participants.Any(p => p.UserId == userB));
    }

    public async Task<IEnumerable<ChatChannel>> GetByParticipantAsync(Guid userId)
    {
        return await _context.ChatChannels
            .Include(c => c.Participants)
            .Where(c => c.Participants.Any(p => p.UserId == userId))
            .ToListAsync();
    }

    public async Task AddAsync(ChatChannel channel)
    {
        await _context.ChatChannels.AddAsync(channel);
    }

    public async Task AddParticipantAsync(ChatChannelParticipant participant)
    {
        await _context.ChatChannelParticipants.AddAsync(participant);
    }

    public async Task<bool> IsParticipantAsync(Guid channelId, Guid userId)
    {
        return await _context.ChatChannelParticipants
            .AnyAsync(p => p.ChannelId == channelId && p.UserId == userId);
    }
}
