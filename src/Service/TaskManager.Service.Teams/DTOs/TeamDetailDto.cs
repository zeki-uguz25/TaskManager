using TaskManager.Domain.Enums;

namespace TaskManager.Service.Teams.DTOs;

public record TeamDetailDto(Guid Id, string Name, string? Description, string Code, bool IsActive, DateTime CreatedAt, IEnumerable<TeamMemberDto> Members);
public record TeamMemberDto(Guid UserId, string FullName, string Email, Roles Role, DateTime JoinedAt);
public record JoinRequestDto(Guid Id, Guid UserId, string Status, DateTime CreatedAt);
public record InviteDto(Guid Id, Guid TeamId, string TeamName, Guid InvitedByUserId, DateTime CreatedAt);
