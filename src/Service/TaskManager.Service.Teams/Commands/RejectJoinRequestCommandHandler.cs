using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Commands;

public class RejectJoinRequestCommand : IRequest
{
    public Guid RequestId { get; set; }
    public Guid RejectingUserId { get; set; }

    public RejectJoinRequestCommand(Guid requestId, Guid rejectingUserId)
    {
        RequestId = requestId;
        RejectingUserId = rejectingUserId;
    }
}

public class RejectJoinRequestCommandHandler : IRequestHandler<RejectJoinRequestCommand>
{
    private readonly ITeamJoinRequestRepository _joinRequestRepository;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public RejectJoinRequestCommandHandler(ITeamJoinRequestRepository joinRequestRepository, ITeamMemberRepository memberRepository, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _joinRequestRepository = joinRequestRepository;
        _memberRepository = memberRepository;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectJoinRequestCommand request, CancellationToken cancellationToken)
    {
        var joinRequest = await _joinRequestRepository.GetByIdAsync(request.RequestId);
        (joinRequest is null).IfTrueThrow(() => new NotFoundException(SharedResource.JoinRequest_NotFound));

        (joinRequest!.Status != JoinRequestStatus.Pending && joinRequest.Status != JoinRequestStatus.ModeratorApproved)
            .IfTrueThrow(() => new ConflictException(SharedResource.JoinRequest_AlreadyProcessed));

        var rejecter = await _memberRepository.GetAsync(joinRequest.TeamId, request.RejectingUserId);
        (rejecter is null || rejecter.Status != MemberStatus.Active)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        bool isManager = rejecter!.Role == Roles.TeamManager;
        bool isModerator = rejecter.Role == Roles.TeamModerator;

        (!isManager && !isModerator)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotAuthorized));

        joinRequest.Status = JoinRequestStatus.Rejected;
        _joinRequestRepository.Update(joinRequest);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(
            joinRequest.UserId,
            "Katılım İsteği Reddedildi",
            "Ekibe katılım isteğiniz reddedildi.",
            NotificationType.TeamJoinRequestRejected,
            cancellationToken);
    }
}
