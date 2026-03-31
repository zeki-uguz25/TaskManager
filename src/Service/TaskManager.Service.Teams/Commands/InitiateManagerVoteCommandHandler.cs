using FluentValidation;
using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Service.Teams.Resources;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Commands;

public class InitiateManagerVoteRequest
{
    public Guid TargetManagerId { get; set; }
    public string Title { get; set; } = string.Empty;
}

public class InitiateManagerVoteCommand : IRequest<InitiateManagerVoteResponse>
{
    public Guid TeamId { get; set; }
    public Guid TargetManagerId { get; set; }
    public Guid InitiatorManagerId { get; set; }
    public string Title { get; set; } = string.Empty;

    public InitiateManagerVoteCommand(Guid teamId, Guid targetManagerId, Guid initiatorManagerId, string title)
    {
        TeamId = teamId;
        TargetManagerId = targetManagerId;
        InitiatorManagerId = initiatorManagerId;
        Title = title;
    }
}

public class InitiateManagerVoteResponse
{
    public Guid VotingSessionId { get; set; }

    public InitiateManagerVoteResponse(Guid votingSessionId)
    {
        VotingSessionId = votingSessionId;
    }
}

public class InitiateManagerVoteCommandValidator : AbstractValidator<InitiateManagerVoteCommand>
{
    public InitiateManagerVoteCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage(_ => ValidationMessages.VoteTitle_Required)
            .MaximumLength(200).WithMessage(_ => ValidationMessages.VoteTitle_MaxLength);

        RuleFor(x => x.TargetManagerId)
            .NotEqual(x => x.InitiatorManagerId).WithMessage(_ => ValidationMessages.Vote_CannotTargetSelf);
    }
}

public class InitiateManagerVoteCommandHandler : IRequestHandler<InitiateManagerVoteCommand, InitiateManagerVoteResponse>
{
    private readonly ITeamMemberRepository _memberRepository;
    private readonly IManagerVoteRepository _voteRepository;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public InitiateManagerVoteCommandHandler(ITeamMemberRepository memberRepository, IManagerVoteRepository voteRepository, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _memberRepository = memberRepository;
        _voteRepository = voteRepository;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task<InitiateManagerVoteResponse> Handle(InitiateManagerVoteCommand request, CancellationToken cancellationToken)
    {
        var initiator = await _memberRepository.GetAsync(request.TeamId, request.InitiatorManagerId);
        (initiator is null || initiator.Role != Roles.TeamManager)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_ManagerOnly));

        var target = await _memberRepository.GetAsync(request.TeamId, request.TargetManagerId);
        (target is null || target.Role != Roles.TeamManager)
            .IfTrueThrow(() => new NotFoundException(SharedResource.Vote_TargetManager_NotFound));

        var existing = await _voteRepository.GetActiveVoteForManagerAsync(request.TeamId, request.TargetManagerId);
        (existing is not null)
            .IfTrueThrow(() => new ConflictException(SharedResource.Vote_AlreadyActive));

        var vote = new ManagerVote
        {
            TeamId = request.TeamId,
            TargetManagerId = request.TargetManagerId,
            InitiatorManagerId = request.InitiatorManagerId,
            Title = request.Title,
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };

        await _voteRepository.AddAsync(vote);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var allMembers = await _memberRepository.GetByTeamIdAsync(request.TeamId);
        foreach (var member in allMembers)
        {
            await _notificationService.SendAsync(
                member.UserId,
                "Manager Vote Started",
                $"A vote has been initiated: \"{request.Title}\".",
                NotificationType.ManagerVoteStarted,
                cancellationToken);
        }

        return new InitiateManagerVoteResponse(vote.Id);
    }
}
