using ParqueSur.Notifications.Contracts.Publishing;

namespace ParqueSur.Notifications.Domain.Constants;

internal static class NotificationConstants
{
    // Públicos en Contracts (NotificationLimits) para que los módulos que publican recorten sus textos
    public const int TitleMaxLength = NotificationLimits.TitleMaxLength;
    public const int BodyMaxLength = NotificationLimits.BodyMaxLength;
    public const int LinkMaxLength = NotificationLimits.LinkMaxLength;
    /// <summary>Largo de la columna del tipo (el enum se guarda como string).</summary>
    public const int TypeMaxLength = 40;
}
