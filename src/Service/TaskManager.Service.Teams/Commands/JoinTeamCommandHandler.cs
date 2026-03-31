using FluentValidation;
using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Service.Teams.Resources;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using NotificationType = TaskManager.Domain.Enums.NotificationType;

namespace TaskManager.Service.Teams.Commands;

public class JoinTeamRequest
{
    public string TeamCode { get; set; } = string.Empty;
}

public class JoinTeamCommand : IRequest
{
    public string TeamCode { get; set; } = string.Empty;
    public Guid UserId { get; set; }

    public JoinTeamCommand(string teamCode, Guid userId)
    {
        TeamCode = teamCode;
        UserId = userId;
    }
}

public class JoinTeamCommandValidator : AbstractValidator<JoinTeamCommand>
{
    public JoinTeamCommandValidator()
    {
        RuleFor(x => x.TeamCode)
            .NotEmpty().WithMessage(_ => ValidationMessages.TeamCode_Required)
            .Length(8).WithMessage(_ => ValidationMessages.TeamCode_Length);
    }
}

public class JoinTeamCommandHandler : IRequestHandler<JoinTeamCommand>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly ITeamJoinRequestRepository _joinRequestRepository;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public JoinTeamCommandHandler(ITeamRepository teamRepository, ITeamMemberRepository memberRepository, ITeamJoinRequestRepository joinRequestRepository, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _teamRepository = teamRepository;
        _memberRepository = memberRepository;
        _joinRequestRepository = joinRequestRepository;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(JoinTeamCommand request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByCodeAsync(request.TeamCode);
        (team is null).IfTrueThrow(() => new NotFoundException(SharedResource.Team_NotFound));

        var activeMembers = (await _memberRepository.GetByTeamIdAsync(team!.Id))
            .Where(m => m.Status == MemberStatus.Active).ToList();

        if (!activeMembers.Any())
        {
            var existingMember = (await _memberRepository.GetByTeamIdAsync(team.Id))
                .FirstOrDefault(m => m.UserId == request.UserId);

            (existingMember is null)
                .IfTrueThrow(() => new ForbiddenException(SharedResource.Member_OnlyFormerMembersCanJoinDirectly));

            existingMember!.Status = MemberStatus.Active;
            existingMember.Role = Roles.TeamManager;
            _memberRepository.Update(existingMember);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        (await _memberRepository.IsMemberAsync(team.Id, request.UserId))
            .IfTrueThrow(() => new ConflictException(SharedResource.Member_AlreadyMember));

        var pending = await _joinRequestRepository.GetPendingRequestAsync(team.Id, request.UserId);
        (pending is not null)
            .IfTrueThrow(() => new ConflictException(SharedResource.JoinRequest_AlreadyPending));

        var joinRequest = new TeamJoinRequest
        {
            TeamId = team.Id,
            UserId = request.UserId,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        await _joinRequestRepository.AddAsync(joinRequest);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var managers = await _memberRepository.GetManagersByTeamIdAsync(team.Id);
        foreach (var manager in managers)
        {
            await _notificationService.SendAsync(
                manager.UserId,
                "New Join Request",
                $"A new request to join the team \"{team.Name}\" has been submitted.",
                NotificationType.TeamJoinRequestReceived,
                cancellationToken);
        }
    }
}
