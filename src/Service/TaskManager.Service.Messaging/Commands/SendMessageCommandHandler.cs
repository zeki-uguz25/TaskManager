using FluentValidation;
using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Service.Messaging.Resources;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Messaging.DTOs;

namespace TaskManager.Service.Messaging.Commands;

public class SendMessageRequest
{
    public string Content { get; set; } = string.Empty;
}

public class SendMessageCommand : IRequest<MessageDto>
{
    public Guid ChannelId { get; set; }
    public Guid SenderId { get; set; }
    public string Content { get; set; } = string.Empty;

    public SendMessageCommand(Guid channelId, Guid senderId, string content)
    {
        ChannelId = channelId;
        SenderId = senderId;
        Content = content;
    }
}

public class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage(_ => ValidationMessages.Content_Required)
            .MaximumLength(4000).WithMessage(_ => ValidationMessages.Content_MaxLength);
    }
}

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, MessageDto>
{
    private readonly IChatChannelRepository _channelRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SendMessageCommandHandler(IChatChannelRepository channelRepository, IMessageRepository messageRepository, IUnitOfWork unitOfWork)
    {
        _channelRepository = channelRepository;
        _messageRepository = messageRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var channel = await _channelRepository.GetByIdAsync(request.ChannelId);
        (channel is null).IfTrueThrow(() => new NotFoundException(SharedResource.Messaging_Channel_NotFound));

        (!(await _channelRepository.IsParticipantAsync(request.ChannelId, request.SenderId)))
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Messaging_NotParticipant));

        var message = new Message
        {
            ChannelId = request.ChannelId,
            SenderId = request.SenderId,
            Content = request.Content
        };

        await _messageRepository.AddAsync(message);

        // Gönderen dışındaki katılımcılar için MessageReceiver oluştur
        foreach (var participant in channel!.Participants.Where(p => p.UserId != request.SenderId))
        {
            await _messageRepository.AddReceiverAsync(new MessageReceiver
            {
                MessageId = message.Id,
                UserId = participant.UserId,
                IsRead = false
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new MessageDto(message.Id, message.ChannelId, message.SenderId, message.Content, message.CreatedAt, false);
    }
}
