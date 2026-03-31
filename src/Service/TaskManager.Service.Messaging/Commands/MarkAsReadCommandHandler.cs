using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Messaging.Commands;

public class MarkAsReadCommand : IRequest
{
    public Guid ChannelId { get; set; }
    public Guid UserId { get; set; }

    public MarkAsReadCommand(Guid channelId, Guid userId)
    {
        ChannelId = channelId;
        UserId = userId;
    }
}

public class MarkAsReadCommandHandler : IRequestHandler<MarkAsReadCommand>
{
    private readonly IChatChannelRepository _channelRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MarkAsReadCommandHandler(IChatChannelRepository channelRepository, IMessageRepository messageRepository, IUnitOfWork unitOfWork)
    {
        _channelRepository = channelRepository;
        _messageRepository = messageRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(MarkAsReadCommand request, CancellationToken cancellationToken)
    {
        var channel = await _channelRepository.GetByIdAsync(request.ChannelId);
        (channel is null).IfTrueThrow(() => new NotFoundException(SharedResource.Messaging_Channel_NotFound));

        (!(await _channelRepository.IsParticipantAsync(request.ChannelId, request.UserId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Messaging_NotParticipant));

        await _messageRepository.MarkAsReadAsync(request.ChannelId, request.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
