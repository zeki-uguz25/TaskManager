namespace TaskManager.Service.Support.DTOs;

public record SupportTicketDto(
    Guid Id,
    Guid UserId,
    string Subject,
    string Body,
    string Status,
    string? Response,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
