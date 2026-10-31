namespace ParqueSur.Notifications.Contracts.Channels;

/// <summary>
/// Por dónde salen los avisos además de la app, que funciona siempre. Apagados por defecto: con un canal apagado no se
/// encola nada, así que tampoco se generan archivos (.eml o mensajes de WhatsApp en carpeta). Se activan con
/// <see cref="EmailKey"/> y <see cref="WhatsAppKey"/>. No afecta al email de recuperar la contraseña, que no es un aviso.
/// </summary>
public record NotificationChannels(bool Email, bool WhatsApp)
{
    public const string EmailKey = "Notifications:EmailEnabled";
    public const string WhatsAppKey = "Notifications:WhatsAppEnabled";
}
