using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using NotificationType = TaskManager.Domain.Enums.NotificationType;

namespace TaskManager.Service.Teams.Commands;

public class ChangeRoleRequest
{
    public Roles NewRole { get; set; }
}

public class ChangeRoleCommand : IRequest
{
    public Guid TeamId { get; set; }
    public Guid TargetUserId { get; set; }
    public Guid RequestingUserId { get; set; }
    public Roles NewRole { get; set; }

    public ChangeRoleCommand(Guid teamId, Guid targetUserId, Guid requestingUserId, Roles newRole)
    {
        TeamId = teamId;
        TargetUserId = targetUserId;
        RequestingUserId = requestingUserId;
        NewRole = newRole;
    }
}

public class ChangeRoleCommandHandler : IRequestHandler<ChangeRoleCommand>
{
    private readonly ITeamMemberRepository _memberRepository;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeRoleCommandHandler(ITeamMemberRepository memberRepository, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _memberRepository = memberRepository;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ChangeRoleCommand request, CancellationToken cancellationToken)
    {
        var requester = await _memberRepository.GetAsync(request.TeamId, request.RequestingUserId);
        (requester is null || requester.Role != Roles.TeamManager)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_ManagerOnly));

        (request.NewRole == Roles.TeamManager)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_VoteRequiredForManager));

        (request.NewRole != Roles.TeamModerator && request.NewRole != Roles.TeamMember)
            .IfTrueThrow(() => new ValidationException(SharedResource.Team_InvalidRole));

        var target = await _memberRepository.GetAsync(request.TeamId, request.TargetUserId);
        (target is null || target.Status != MemberStatus.Active)
            .IfTrueThrow(() => new NotFoundException(SharedResource.Member_NotFound));

        target!.Role = request.NewRole;
        _memberRepository.Update(target);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(
            request.TargetUserId,
            "Role Changed",
            $"Your role in the team has been changed to {request.NewRole}.",
            NotificationType.RoleChanged,
            cancellationToken);
    }
}
