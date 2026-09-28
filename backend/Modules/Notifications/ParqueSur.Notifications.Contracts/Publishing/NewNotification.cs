using ParqueSur.Notifications.Contracts.Enums;

namespace ParqueSur.Notifications.Contracts.Publishing;

/// <summary>
/// Una notificación para <paramref name="UserId"/>, con el texto ya armado en español (es contenido para el usuario:
/// el mismo texto servirá para email y avisos al celular). <paramref name="Link"/>: ruta interna del frontend.
/// </summary>
public record NewNotification(
    Guid UserId,
    NotificationType Type,
    string Title,
    string Body,
    string? Link);
