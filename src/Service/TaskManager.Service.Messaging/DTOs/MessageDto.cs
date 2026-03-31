namespace TaskManager.Service.Messaging.DTOs;

public record MessageDto(
    Guid Id,
    Guid ChannelId,
    Guid SenderId,
    string Content,
    DateTime CreatedAt,
    bool? IsRead  // null = başkasının mesajı, true/false = kendi mesajının okunma durumu
);

public record ChannelDto(
    Guid Id,
    string Name,
    string Type,
    Guid? TeamId,
    Guid? TaskId,
    DateTime CreatedAt
);
