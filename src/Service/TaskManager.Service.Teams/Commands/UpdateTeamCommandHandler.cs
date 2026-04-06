using FluentValidation;
using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Interfaces;
using TaskManager.Service.Teams.Resources;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Commands;

public class UpdateTeamRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateTeamCommand : IRequest
{
    public Guid TeamId { get; set; }
    public Guid RequestingUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public UpdateTeamCommand(Guid teamId, Guid requestingUserId, string name, string? description)
    {
        TeamId = teamId;
        RequestingUserId = requestingUserId;
        Name = name;
        Description = description;
    }
}

public class UpdateTeamCommandValidator : AbstractValidator<UpdateTeamCommand>
{
    public UpdateTeamCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(_ => ValidationMessages.TeamName_Required)
            .MaximumLength(100).WithMessage(_ => ValidationMessages.TeamName_MaxLength);

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage(_ => ValidationMessages.Description_MaxLength);
    }
}

public class UpdateTeamCommandHandler : IRequestHandler<UpdateTeamCommand>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    public UpdateTeamCommandHandler(ITeamRepository teamRepository, ITeamMemberRepository memberRepository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _teamRepository = teamRepository;
        _memberRepository = memberRepository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task Handle(UpdateTeamCommand request, CancellationToken cancellationToken)
    {
        var requester = await _memberRepository.GetAsync(request.TeamId, request.RequestingUserId);
        (requester is null || requester.Role != Roles.TeamManager)
            .IfTrueThrow(() => new ForbiddenException(SharedResource.Team_ManagerOnly));

        var team = await _teamRepository.GetByIdAsync(request.TeamId);
        (team is null).IfTrueThrow(() => new NotFoundException(SharedResource.Team_NotFound));

        team!.Name = request.Name;
        team.Description = request.Description;

        _teamRepository.Update(team);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _cache.Remove(CacheKeys.AllTeams);
    }
}
