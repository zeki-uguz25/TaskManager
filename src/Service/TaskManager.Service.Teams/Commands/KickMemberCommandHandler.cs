using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using NotificationType = TaskManager.Domain.Enums.NotificationType;

namespace TaskManager.Service.Teams.Commands;

public class KickMemberCommand : IRequest
{
    public Guid TeamId { get; set; }
    public Guid TargetUserId { get; set; }
    public Guid RequestingUserId { get; set; }

    public KickMemberCommand(Guid teamId, Guid targetUserId, Guid requestingUserId)
    {
        TeamId = teamId;
        TargetUserId = targetUserId;
        RequestingUserId = requestingUserId;
    }
}

public class KickMemberCommandHandler : IRequestHandler<KickMemberCommand>
{
    private readonly ITeamMemberRepository _memberRepository;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public KickMemberCommandHandler(ITeamMemberRepository memberRepository, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _memberRepository = memberRepository;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(KickMemberCommand request, CancellationToken cancellationToken)
    {
        var requester = await _memberRepository.GetAsync(request.TeamId, request.RequestingUserId);
        (requester is null || requester.Status != MemberStatus.Active)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        var target = await _memberRepository.GetAsync(request.TeamId, request.TargetUserId);
        (target is null || target.Status != MemberStatus.Active)
            .IfTrueThrow(() => new NotFoundException(SharedResource.Member_NotFound));

        (target!.Role == Roles.TeamManager)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Member_CannotKickManager));

        (target.Role == Roles.TeamModerator && requester!.Role != Roles.TeamManager)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Member_ModeratorKickManagerOnly));

        (requester!.Role != Roles.TeamManager && requester.Role != Roles.TeamModerator)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotAuthorized));

        target.Status = MemberStatus.Passive;
        _memberRepository.Update(target);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(
            request.TargetUserId,
            "Removed from Team",
            "You have been removed from the team.",
            NotificationType.KickedFromTeam,
            cancellationToken);
    }
}
