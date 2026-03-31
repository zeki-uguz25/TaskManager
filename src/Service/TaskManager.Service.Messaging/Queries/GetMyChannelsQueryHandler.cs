using MediatR;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Messaging.DTOs;

namespace TaskManager.Service.Messaging.Queries;

public class GetMyChannelsQuery : IRequest<GetMyChannelsResponse>
{
    public Guid UserId { get; set; }

    public GetMyChannelsQuery(Guid userId)
    {
        UserId = userId;
    }
}

public class GetMyChannelsResponse
{
    public List<ChannelDto> Channels { get; set; }

    public GetMyChannelsResponse(List<ChannelDto> channels)
    {
        Channels = channels;
    }
}

public class GetMyChannelsQueryHandler : IRequestHandler<GetMyChannelsQuery, GetMyChannelsResponse>
{
    private readonly IChatChannelRepository _channelRepository;

    public GetMyChannelsQueryHandler(IChatChannelRepository channelRepository)
    {
        _channelRepository = channelRepository;
    }

    public async Task<GetMyChannelsResponse> Handle(GetMyChannelsQuery request, CancellationToken cancellationToken)
    {
        var channels = await _channelRepository.GetByParticipantAsync(request.UserId);

        var dtos = channels.Select(c => new ChannelDto(
            c.Id, c.Name, c.Type.ToString(), c.TeamId, c.TaskId, c.CreatedAt
        )).ToList();

        return new GetMyChannelsResponse(dtos);
    }
}
