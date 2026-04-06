using FluentValidation;
using MediatR;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Service.Teams.Resources;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Teams.Commands;

public class CreateTeamRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateTeamCommand : IRequest<CreateTeamResponse>
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid CreatedByUserId { get; set; }

    public CreateTeamCommand(string name, string? description, Guid createdByUserId)
    {
        Name = name;
        Description = description;
        CreatedByUserId = createdByUserId;
    }
}

public class CreateTeamResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int MemberCount { get; set; }
    public DateTime CreatedAt { get; set; }

    public CreateTeamResponse(Guid id, string name, string? description, string code, bool isActive, int memberCount, DateTime createdAt)
    {
        Id = id;
        Name = name;
        Description = description;
        Code = code;
        IsActive = isActive;
        MemberCount = memberCount;
        CreatedAt = createdAt;
    }
}

public class CreateTeamCommandValidator : AbstractValidator<CreateTeamCommand>
{
    public CreateTeamCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(_ => ValidationMessages.TeamName_Required)
            .MaximumLength(100).WithMessage(_ => ValidationMessages.TeamName_MaxLength);

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage(_ => ValidationMessages.Description_MaxLength);
    }
}

public class CreateTeamCommandHandler : IRequestHandler<CreateTeamCommand, CreateTeamResponse>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMemberRepository _memberRepository;
    private readonly IChannelCreationService _channelCreation;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    public CreateTeamCommandHandler(ITeamRepository teamRepository, ITeamMemberRepository memberRepository, IChannelCreationService channelCreation, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _teamRepository = teamRepository;
        _memberRepository = memberRepository;
        _channelCreation = channelCreation;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task<CreateTeamResponse> Handle(CreateTeamCommand request, CancellationToken cancellationToken)
    {
        var code = GenerateCode();
        var team = new Team
        {
            Name = request.Name,
            Description = request.Description,
            Code = code,
            CreatedByUserId = request.CreatedByUserId
        };

        await _teamRepository.AddAsync(team);

        var manager = new TeamMember
        {
            UserId = request.CreatedByUserId,
            TeamId = team.Id,
            Role = Roles.TeamManager,
            JoinedAt = DateTime.UtcNow
        };

        await _memberRepository.AddAsync(manager);
        await _channelCreation.CreateTeamChannelAsync(team.Id, request.CreatedByUserId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _cache.Remove(CacheKeys.AllTeams);

        return new CreateTeamResponse(team.Id, team.Name, team.Description, team.Code, team.IsActive, 1, team.CreatedAt);
    }

    private static string GenerateCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        return new string(Enumerable.Repeat(chars, 8).Select(s => s[Random.Shared.Next(s.Length)]).ToArray());
    }
}
