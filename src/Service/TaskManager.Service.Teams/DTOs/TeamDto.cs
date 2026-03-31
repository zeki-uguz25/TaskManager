namespace TaskManager.Service.Teams.DTOs;

public record TeamDto(Guid Id, string Name, string? Description, string Code, bool IsActive, int MemberCount, DateTime CreatedAt);
