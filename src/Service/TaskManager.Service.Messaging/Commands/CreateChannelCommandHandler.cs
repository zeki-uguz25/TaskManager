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

public class CreatePrivateChannelRequest
{
    public Guid TargetUserId { get; set; }
}

public class CreateTeamChannelRequest
{
    public Guid TeamId { get; set; }
}

public class CreatePrivateChannelCommand : IRequest<ChannelDto>
{
    public Guid RequestingUserId { get; set; }
    public Guid TargetUserId { get; set; }

    public CreatePrivateChannelCommand(Guid requestingUserId, Guid targetUserId)
    {
        RequestingUserId = requestingUserId;
        TargetUserId = targetUserId;
    }
}

public class CreatePrivateChannelCommandValidator : AbstractValidator<CreatePrivateChannelCommand>
{
    public CreatePrivateChannelCommandValidator()
    {
        RuleFor(x => x.TargetUserId)
            .NotEmpty().WithMessage(_ => ValidationMessages.TargetUser_Required)
            .Must((cmd, targetId) => targetId != cmd.RequestingUserId)
            .WithMessage(_ => ValidationMessages.TargetUser_CannotBeSelf);
    }
}

public class CreatePrivateChannelCommandHandler : IRequestHandler<CreatePrivateChannelCommand, ChannelDto>
{
    private readonly IChatChannelRepository _channelRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreatePrivateChannelCommandHandler(IChatChannelRepository channelRepository, IUnitOfWork unitOfWork)
    {
        _channelRepository = channelRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ChannelDto> Handle(CreatePrivateChannelCommand request, CancellationToken cancellationToken)
    {
        var existing = await _channelRepository.GetPrivateChannelAsync(request.RequestingUserId, request.TargetUserId);
        if (existing is not null)
            return new ChannelDto(existing.Id, existing.Name, existing.Type.ToString(), existing.TeamId, existing.TaskId, existing.CreatedAt);

        var channel = new ChatChannel
        {
            Name = $"private-{request.RequestingUserId}-{request.TargetUserId}",
            Type = ChannelType.Private,
            CreatedBy = request.RequestingUserId
        };

        await _channelRepository.AddAsync(channel);

        await _channelRepository.AddParticipantAsync(new ChatChannelParticipant { ChannelId = channel.Id, UserId = request.RequestingUserId });
        await _channelRepository.AddParticipantAsync(new ChatChannelParticipant { ChannelId = channel.Id, UserId = request.TargetUserId });

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ChannelDto(channel.Id, channel.Name, channel.Type.ToString(), channel.TeamId, channel.TaskId, channel.CreatedAt);
    }
}
