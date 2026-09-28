using ParqueSur.Notifications.Contracts.Enums;

namespace ParqueSur.Notifications.Contracts.Dtos;

/// <summary>Una notificación del usuario. <paramref name="Link"/> es una ruta interna del frontend (p. ej. <c>/membership</c>).</summary>
public record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Body,
    string? Link,
    DateTime CreatedAt,
    DateTime? ReadAt);

public record UnreadCountDto(int Count);
