namespace ParqueSur.Notifications.Contracts.Publishing;

/// <summary>Largos máximos del texto de una notificación, para que quien la arma pueda recortarlo.</summary>
public static class NotificationLimits
{
    public const int TitleMaxLength = 120;
    public const int BodyMaxLength = 500;
    public const int LinkMaxLength = 200;
}
