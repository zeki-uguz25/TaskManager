using TaskManager.Domain.Enums;

namespace TaskManager.Service.Tasks.DTOs;

public record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    Guid TeamId,
    Guid? ParentTaskId,
    Guid CreatedByUserId,
    string Status,
    string Importance,
    int? MaxAssigneeCount,
    DateTime? Deadline,
    DateTime? CompletedAt,
    DateTime CreatedAt,
    List<TaskAssignmentDto> Assignments,
    List<TaskApplicationDto> Applications
);

public record TaskAssignmentDto(
    Guid UserId,
    string AssignmentStatus,
    DateTime AssignedAt
);

public record TaskApplicationDto(
    Guid Id,
    Guid UserId,
    string Status,
    string? Note,
    DateTime AppliedAt
);
