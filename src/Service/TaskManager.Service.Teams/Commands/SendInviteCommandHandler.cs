using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Teams.Services;
using NotificationType = TaskManager.Domain.Enums.NotificationType;

namespace TaskManager.Service.Teams.Commands;

public class SendInviteRequest
{
    public Guid TargetUserId { get; set; }
}

public class SendInviteCommand : IRequest
{
    public Guid TeamId { get; set; }
    public Guid TargetUserId { get; set; }
    public Guid InvitedByUserId { get; set; }

    public SendInviteCommand(Guid teamId, Guid targetUserId, Guid invitedByUserId)
    {
        TeamId = teamId;
        TargetUserId = targetUserId;
        InvitedByUserId = invitedByUserId;
    }
}

public class SendInviteCommandHandler : IRequestHandler<SendInviteCommand>
{
    private readonly ITeamMemberRepository _memberRepository;
    private readonly ITeamJoinRequestRepository _joinRequestRepository;
    private readonly ITeamRepository _teamRepository;
    private readonly IUserRepository _userRepository;
    private readonly INotificationService _notificationService;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;

    public SendInviteCommandHandler(
        ITeamMemberRepository memberRepository,
        ITeamJoinRequestRepository joinRequestRepository,
        ITeamRepository teamRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        IEmailService emailService,
        IUnitOfWork unitOfWork)
    {
        _memberRepository = memberRepository;
        _joinRequestRepository = joinRequestRepository;
        _teamRepository = teamRepository;
        _userRepository = userRepository;
        _notificationService = notificationService;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SendInviteCommand request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(request.TeamId);
        (team is null).IfTrueThrow(() => new NotFoundException(SharedResource.Team_NotFound));

        var inviter = await _memberRepository.GetAsync(request.TeamId, request.InvitedByUserId);
        (inviter is null || inviter.Status != MemberStatus.Active)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        (inviter!.Role != Roles.TeamManager && inviter.Role != Roles.TeamModerator)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotAuthorized));

        var existingMember = await _memberRepository.GetAsync(request.TeamId, request.TargetUserId);
        (existingMember is not null && existingMember.Status == MemberStatus.Active)
            .IfTrueThrow(() => new ConflictException(SharedResource.Member_AlreadyMember));

        var existingInvite = await _joinRequestRepository.GetPendingInviteAsync(request.TeamId, request.TargetUserId);
        (existingInvite is not null)
            .IfTrueThrow(() => new ConflictException(SharedResource.Team_InviteAlreadySent));

        var invite = new TeamJoinRequest
        {
            TeamId = request.TeamId,
            UserId = request.TargetUserId,
            IsInvite = true,
            InvitedByUserId = request.InvitedByUserId,
            Status = JoinRequestStatus.Pending
        };

        await _joinRequestRepository.AddAsync(invite);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(
            request.TargetUserId,
            "Team Invitation",
            $"You have been invited to join the team \"{team!.Name}\".",
            NotificationType.TeamInviteReceived,
            cancellationToken);

        var targetUser = await _userRepository.GetByIdAsync(request.TargetUserId);
        if (targetUser is not null)
        {
            try
            {
                await _emailService.SendAsync(
                    targetUser.Email,
                    "Ekip Daveti",
                    $"<p>Merhaba,</p><p><b>{team.Name}</b> ekibine davet edildiniz. Uygulamaya giriş yaparak daveti kabul edebilirsiniz.</p>",
                    cancellationToken);
            }
            catch { }
        }
    }
}
