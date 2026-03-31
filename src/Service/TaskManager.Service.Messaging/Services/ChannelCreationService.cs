using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Messaging.Services;

public class ChannelCreationService : IChannelCreationService
{
    private readonly IChatChannelRepository _channelRepository;

    public ChannelCreationService(IChatChannelRepository channelRepository)
    {
        _channelRepository = channelRepository;
    }

    public async Task CreateTeamChannelAsync(Guid teamId, Guid createdByUserId, CancellationToken cancellationToken = default)
    {
        var existing = await _channelRepository.GetByTeamIdAsync(teamId);
        if (existing is not null)
            return;

        var channel = new ChatChannel
        {
            Name = $"team-{teamId}",
            Type = ChannelType.Team,
            TeamId = teamId,
            CreatedBy = createdByUserId
        };

        await _channelRepository.AddAsync(channel);
        await _channelRepository.AddParticipantAsync(new ChatChannelParticipant
        {
            ChannelId = channel.Id,
            UserId = createdByUserId
        });
    }

    public async Task CreateTaskChannelAsync(Guid taskId, Guid createdByUserId, CancellationToken cancellationToken = default)
    {
        var existing = await _channelRepository.GetByTaskIdAsync(taskId);
        if (existing is not null)
            return;

        var channel = new ChatChannel
        {
            Name = $"task-{taskId}",
            Type = ChannelType.Task,
            TaskId = taskId,
            CreatedBy = createdByUserId
        };

        await _channelRepository.AddAsync(channel);
        await _channelRepository.AddParticipantAsync(new ChatChannelParticipant
        {
            ChannelId = channel.Id,
            UserId = createdByUserId
        });
    }
}
