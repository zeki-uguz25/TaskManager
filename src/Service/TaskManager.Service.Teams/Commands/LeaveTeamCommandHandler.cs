using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Commands;

public class LeaveTeamCommand : IRequest
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }

    public LeaveTeamCommand(Guid teamId, Guid userId)
    {
        TeamId = teamId;
        UserId = userId;
    }
}

public class LeaveTeamCommandHandler : IRequestHandler<LeaveTeamCommand>
{
    private readonly ITeamMemberRepository _memberRepository;
    private readonly ITeamRepository _teamRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LeaveTeamCommandHandler(ITeamMemberRepository memberRepository, ITeamRepository teamRepository, IUnitOfWork unitOfWork)
    {
        _memberRepository = memberRepository;
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(LeaveTeamCommand request, CancellationToken cancellationToken)
    {
        var member = await _memberRepository.GetAsync(request.TeamId, request.UserId);
        (member is null || member.Status != MemberStatus.Active)
            .IfTrueThrow(() => new NotFoundException(SharedResource.Member_Membership_NotFound));

        bool wasManager = member!.Role == Roles.TeamManager;
        member.Status = MemberStatus.Passive;
        _memberRepository.Update(member);

        var remaining = (await _memberRepository.GetByTeamIdAsync(request.TeamId))
            .Where(m => m.UserId != request.UserId)
            .ToList();

        if (remaining.Count == 0)
        {
            // Son üye ayrıldı, ekibi pasife al
            var team = await _teamRepository.GetByIdAsync(request.TeamId);
            if (team is not null)
            {
                team.IsActive = false;
                _teamRepository.Update(team);
            }
        }
        else if (wasManager)
        {
            // Yönetici ayrıldı, bir sonraki üyeyi yönetici yap
            var next = remaining
                .OrderByDescending(m => m.Role == Roles.TeamModerator)
                .ThenBy(m => m.JoinedAt)
                .First();

            next.Role = Roles.TeamManager;
            _memberRepository.Update(next);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
