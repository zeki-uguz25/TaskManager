using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Interfaces;

public interface IChatChannelRepository
{
    Task<ChatChannel?> GetByIdAsync(Guid id);
    Task<ChatChannel?> GetByIdWithMessagesAsync(Guid id);
    Task<ChatChannel?> GetByTeamIdAsync(Guid teamId);
    Task<ChatChannel?> GetByTaskIdAsync(Guid taskId);
    Task<ChatChannel?> GetPrivateChannelAsync(Guid userA, Guid userB);
    Task<IEnumerable<ChatChannel>> GetByParticipantAsync(Guid userId);
    Task AddAsync(ChatChannel channel);
    Task AddParticipantAsync(ChatChannelParticipant participant);
    Task<bool> IsParticipantAsync(Guid channelId, Guid userId);
}
