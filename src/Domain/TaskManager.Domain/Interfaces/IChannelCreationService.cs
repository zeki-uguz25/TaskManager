namespace TaskManager.Domain.Interfaces;

public interface IChannelCreationService
{
    Task CreateTeamChannelAsync(Guid teamId, Guid createdByUserId, CancellationToken cancellationToken = default);
    Task CreateTaskChannelAsync(Guid taskId, Guid createdByUserId, CancellationToken cancellationToken = default);
}
