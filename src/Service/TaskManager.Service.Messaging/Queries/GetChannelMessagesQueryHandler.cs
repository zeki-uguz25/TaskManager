using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Messaging.DTOs;

namespace TaskManager.Service.Messaging.Queries;

public class GetChannelMessagesQuery : IRequest<GetChannelMessagesResponse>
{
    public Guid ChannelId { get; set; }
    public Guid RequestingUserId { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }

    public GetChannelMessagesQuery(Guid channelId, Guid requestingUserId, int page, int pageSize)
    {
        ChannelId = channelId;
        RequestingUserId = requestingUserId;
        Page = page;
        PageSize = pageSize;
    }
}

public class GetChannelMessagesResponse
{
    public List<MessageDto> Messages { get; set; }

    public GetChannelMessagesResponse(List<MessageDto> messages)
    {
        Messages = messages;
    }
}

public class GetChannelMessagesQueryHandler : IRequestHandler<GetChannelMessagesQuery, GetChannelMessagesResponse>
{
    private readonly IChatChannelRepository _channelRepository;
    private readonly IMessageRepository _messageRepository;

    public GetChannelMessagesQueryHandler(IChatChannelRepository channelRepository, IMessageRepository messageRepository)
    {
        _channelRepository = channelRepository;
        _messageRepository = messageRepository;
    }

    public async Task<GetChannelMessagesResponse> Handle(GetChannelMessagesQuery request, CancellationToken cancellationToken)
    {
        var channel = await _channelRepository.GetByIdAsync(request.ChannelId);
        (channel is null).IfTrueThrow(() => new NotFoundException(SharedResource.Messaging_Channel_NotFound));

        (!(await _channelRepository.IsParticipantAsync(request.ChannelId, request.RequestingUserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Messaging_NotParticipant));

        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 20 : request.PageSize;

        var messages = await _messageRepository.GetByChannelIdAsync(request.ChannelId, page, pageSize);

        var dtos = messages.Select(m =>
        {
            bool? isRead = null;
            if (m.SenderId == request.RequestingUserId)
                isRead = m.Receivers.Any(r => r.IsRead);

            return new MessageDto(m.Id, m.ChannelId, m.SenderId, m.Content, m.CreatedAt, isRead);
        }).ToList();

        return new GetChannelMessagesResponse(dtos);
    }
}
