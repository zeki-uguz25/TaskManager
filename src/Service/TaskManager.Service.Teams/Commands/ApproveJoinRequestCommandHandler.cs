using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Commands;

public class ApproveJoinRequestCommand : IRequest
{
    public Guid RequestId { get; set; }
    public Guid ApprovingUserId { get; set; }

    public ApproveJoinRequestCommand(Guid requestId, Guid approvingUserId)
    {
        RequestId = requestId;
        ApprovingUserId = approvingUserId;
    }
}

public class ApproveJoinRequestCommandHandler : IRequestHandler<ApproveJoinRequestCommand>
{
    private readonly ITeamJoinRequestRepository _joinRequestRepository;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly IUserRepository _userRepository;
    private readonly INotificationService _notificationService;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;

    public ApproveJoinRequestCommandHandler(
        ITeamJoinRequestRepository joinRequestRepository,
        ITeamMemberRepository memberRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        IEmailService emailService,
        IUnitOfWork unitOfWork)
    {
        _joinRequestRepository = joinRequestRepository;
        _memberRepository = memberRepository;
        _userRepository = userRepository;
        _notificationService = notificationService;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ApproveJoinRequestCommand request, CancellationToken cancellationToken)
    {
        var joinRequest = await _joinRequestRepository.GetByIdAsync(request.RequestId);
        (joinRequest is null).IfTrueThrow(() => new NotFoundException(SharedResource.JoinRequest_NotFound));

        var approver = await _memberRepository.GetAsync(joinRequest!.TeamId, request.ApprovingUserId);
        (approver is null || approver.Status != MemberStatus.Active)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotMember));

        bool isManager = approver!.Role == Roles.TeamManager;
        bool isModerator = approver.Role == Roles.TeamModerator;

        (!isManager && !isModerator)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotAuthorized));

        if (isModerator)
        {
            joinRequest.Status = JoinRequestStatus.ModeratorApproved;
            joinRequest.ModeratorApprovedBy = request.ApprovingUserId;
            _joinRequestRepository.Update(joinRequest);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        var existingMember = await _memberRepository.GetAsync(joinRequest.TeamId, joinRequest.UserId);
        if (existingMember is not null)
        {
            existingMember.Status = MemberStatus.Active;
            _memberRepository.Update(existingMember);
        }
        else
        {
            await _memberRepository.AddAsync(new TeamMember
            {
                UserId = joinRequest.UserId,
                TeamId = joinRequest.TeamId,
                Role = Roles.TeamMember,
                JoinedAt = DateTime.UtcNow
            });
        }

        joinRequest.Status = JoinRequestStatus.Approved;
        _joinRequestRepository.Update(joinRequest);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(
            joinRequest.UserId,
            "Katılım İsteği Onaylandı",
            "Ekibe katılım isteğiniz onaylandı.",
            NotificationType.TeamJoinRequestApproved,
            cancellationToken);

        var joinedUser = await _userRepository.GetByIdAsync(joinRequest.UserId);
        if (joinedUser is not null)
        {
            try
            {
                await _emailService.SendAsync(
                    joinedUser.Email,
                    "Ekibe Katılım İsteğiniz Onaylandı",
                    "<p>Merhaba,</p><p>Ekibe katılım isteğiniz onaylandı. Ekibe hoş geldiniz!</p>",
                    cancellationToken);
            }
            catch { }
        }
    }
}
