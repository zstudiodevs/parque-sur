namespace ParqueSur.Notifications.Contracts.WhatsApp;

/// <summary>Un mensaje de WhatsApp para un teléfono (<paramref name="To"/> en formato E.164).</summary>
public record WhatsAppMessage(string To, string Text);

/// <summary>
/// El envío real: hoy una carpeta de archivos (desarrollo y demo) o solo el log; más adelante la API de WhatsApp de
/// Meta. Lo elige la configuración (<c>WhatsApp:*</c>); los tests lo reemplazan para leer lo enviado.
/// </summary>
public interface IWhatsAppTransport
{
    Task DeliverAsync(WhatsAppMessage message, CancellationToken cancellationToken);
}
