using ParqueSur.Notifications.Contracts.Enums;

namespace ParqueSur.Notifications.Contracts.Publishing;

/// <summary>
/// Una notificación para <paramref name="UserId"/>, con el texto ya armado en español (es contenido para el usuario:
/// el mismo texto sirve para el email). <paramref name="Link"/>: ruta interna del frontend.
/// </summary>
/// <param name="SendEmail">Además de en la app, se manda por email (solo lo importante: afiliación, citaciones, suspensiones).</param>
/// <param name="SendWhatsApp">
/// Además de en la app, se manda por WhatsApp si el canal está activo y el usuario tiene teléfono y dio su
/// consentimiento. Junto con <paramref name="SendEmail"/>, el email queda de respaldo: sale solo si no salió por WhatsApp.
/// </param>
public record NewNotification(
    Guid UserId,
    NotificationType Type,
    string Title,
    string Body,
    string? Link,
    bool SendEmail = false,
    bool SendWhatsApp = false);
