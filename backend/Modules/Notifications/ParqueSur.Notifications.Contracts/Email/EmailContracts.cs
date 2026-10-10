namespace ParqueSur.Notifications.Contracts.Email;

/// <summary>Un email para una dirección, con el texto plano (siempre) y opcionalmente HTML.</summary>
public record EmailMessage(string To, string Subject, string TextBody, string? HtmlBody = null);

/// <summary>
/// Lo usan los demás módulos para mandar un email. Encola y vuelve enseguida: el envío lo hace un proceso en segundo plano
/// (con reintentos), así que una petición nunca espera al servidor de correo ni falla por él.
/// </summary>
public interface IEmailSender
{
    ValueTask SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

/// <summary>
/// El envío real (SMTP, una carpeta de archivos .eml en desarrollo o solo el log). Lo elige la configuración
/// (<c>Email:*</c>); los tests lo reemplazan para leer lo enviado.
/// </summary>
public interface IEmailTransport
{
    Task DeliverAsync(EmailMessage message, CancellationToken cancellationToken);
}
