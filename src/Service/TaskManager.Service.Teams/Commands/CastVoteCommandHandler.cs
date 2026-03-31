using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Commands;

public class CastVoteRequest
{
    public bool Choice { get; set; }
}

public class CastVoteCommand : IRequest
{
    public Guid VotingSessionId { get; set; }
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public bool Choice { get; set; }

    public CastVoteCommand(Guid votingSessionId, Guid teamId, Guid userId, bool choice)
    {
        VotingSessionId = votingSessionId;
        TeamId = teamId;
        UserId = userId;
        Choice = choice;
    }
}

public class CastVoteCommandHandler : IRequestHandler<CastVoteCommand>
{
    private readonly IManagerVoteRepository _voteRepository;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CastVoteCommandHandler(IManagerVoteRepository voteRepository, ITeamMemberRepository memberRepository, IUnitOfWork unitOfWork)
    {
        _voteRepository = voteRepository;
        _memberRepository = memberRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CastVoteCommand request, CancellationToken cancellationToken)
    {
        var session = await _voteRepository.GetByIdAsync(request.VotingSessionId);
        (session is null || session.Status != VoteStatus.InProgress)
            .IfTrueThrow(() => new NotFoundException(SharedResource.Vote_NotFound));

        var voter = await _memberRepository.GetAsync(request.TeamId, request.UserId);
        (voter is null || voter.Role != Roles.TeamManager)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Vote_ManagerOnly));

        session!.Votes.Any(v => v.UserId == request.UserId)
            .IfTrueThrow(() => new ConflictException(SharedResource.Vote_AlreadyVoted));

        session.Votes.Add(new Vote
        {
            UserId = request.UserId,
            VotingSessionId = session.Id,
            VoteChoice = request.Choice
        });

        var allManagers = await _memberRepository.GetManagersByTeamIdAsync(request.TeamId);
        if (session.Votes.Count >= allManagers.Count())
        {
            int yesVotes = session.Votes.Count(v => v.VoteChoice);
            int noVotes = session.Votes.Count(v => !v.VoteChoice);

            session.Status = VoteStatus.Completed;
            session.Result = yesVotes > noVotes;

            if (session.Result == true)
            {
                var targetMember = await _memberRepository.GetAsync(request.TeamId, session.TargetManagerId);
                if (targetMember is not null)
                {
                    targetMember.Role = Roles.TeamMember;
                    _memberRepository.Update(targetMember);
                }
            }
        }

        _voteRepository.Update(session);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
