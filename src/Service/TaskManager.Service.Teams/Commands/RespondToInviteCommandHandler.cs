using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Commands;

public class RespondToInviteRequest
{
    public bool Accept { get; set; }
}

public class RespondToInviteCommand : IRequest
{
    public Guid InviteId { get; set; }
    public Guid UserId { get; set; }
    public bool Accept { get; set; }

    public RespondToInviteCommand(Guid inviteId, Guid userId, bool accept)
    {
        InviteId = inviteId;
        UserId = userId;
        Accept = accept;
    }
}

public class RespondToInviteCommandHandler : IRequestHandler<RespondToInviteCommand>
{
    private readonly ITeamJoinRequestRepository _joinRequestRepository;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RespondToInviteCommandHandler(
        ITeamJoinRequestRepository joinRequestRepository,
        ITeamMemberRepository memberRepository,
        IUnitOfWork unitOfWork)
    {
        _joinRequestRepository = joinRequestRepository;
        _memberRepository = memberRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RespondToInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await _joinRequestRepository.GetByIdAsync(request.InviteId);
        (invite is null || !invite.IsInvite).IfTrueThrow(() => new NotFoundException(SharedResource.Team_InviteNotFound));

        (invite!.UserId != request.UserId)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_NotAuthorized));

        (invite.Status != JoinRequestStatus.Pending)
            .IfTrueThrow(() => new ConflictException(SharedResource.JoinRequest_AlreadyProcessed));

        if (request.Accept)
        {
            invite.Status = JoinRequestStatus.Approved;

            var existingMember = await _memberRepository.GetAsync(invite.TeamId, invite.UserId);
            if (existingMember is not null)
            {
                existingMember.Status = MemberStatus.Active;
                existingMember.Role = Roles.TeamMember;
                existingMember.JoinedAt = DateTime.UtcNow;
                _memberRepository.Update(existingMember);
            }
            else
            {
                await _memberRepository.AddAsync(new TeamMember
                {
                    TeamId = invite.TeamId,
                    UserId = invite.UserId,
                    Role = Roles.TeamMember,
                    Status = MemberStatus.Active,
                    JoinedAt = DateTime.UtcNow
                });
            }
        }
        else
        {
            invite.Status = JoinRequestStatus.Rejected;
        }

        _joinRequestRepository.Update(invite);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
