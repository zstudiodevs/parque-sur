using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Application.Extensions;
using ParqueSur.Notifications.Contracts.Email;

namespace ParqueSur.Notifications.Application.Email;

/// <summary>
/// Configuración del envío de emails (sección <c>Email</c>): con <c>Provider</c> = <c>Brevo</c> (y <c>ApiKey</c>) se
/// manda por la API HTTP de Brevo (producción: Render bloquea SMTP); si no, con <c>Smtp:Host</c> se manda por SMTP; si
/// no, con <c>PickupDirectory</c> se guarda cada email como un archivo .eml en esa carpeta (desarrollo); si tampoco,
/// solo se registra en el log.
/// </summary>
internal sealed record EmailOptions(
    string From,
    string? SmtpHost,
    int SmtpPort,
    string? SmtpUser,
    string? SmtpPassword,
    bool SmtpEnableSsl,
    string? PickupDirectory,
    string? Provider = null,
    string? ApiKey = null)
{
    public const string DefaultFrom = "Club Parque Sur <no-reply@parquesur.test>";
    public const string BrevoProvider = "Brevo";

    public bool UsesBrevo => Provider is not null;

    /// <summary>Lanza si la configuración no sirve (proveedor desconocido o sin clave): mejor no arrancar que perder emails.</summary>
    public static EmailOptions Read(IConfiguration configuration)
    {
        var provider = NotBlank(configuration["Email:Provider"]);
        var apiKey = NotBlank(configuration["Email:ApiKey"]);
        if (provider is not null)
        {
            if (!string.Equals(provider, BrevoProvider, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Unknown email provider '{provider}' (Email:Provider). Supported: {BrevoProvider}.");
            if (apiKey is null)
                throw new InvalidOperationException($"Email:ApiKey is required with Email:Provider = {BrevoProvider}.");
            provider = BrevoProvider;
        }

        return new(
            NotBlank(configuration["Email:From"]) ?? DefaultFrom,
            NotBlank(configuration["Email:Smtp:Host"]),
            int.TryParse(configuration["Email:Smtp:Port"], out var port) ? port : 587,
            NotBlank(configuration["Email:Smtp:User"]),
            NotBlank(configuration["Email:Smtp:Password"]),
            !bool.TryParse(configuration["Email:Smtp:EnableSsl"], out var ssl) || ssl,
            NotBlank(configuration["Email:PickupDirectory"]),
            provider,
            apiKey);
    }

    private static string? NotBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Sin contraseñas ni claves si alguna vez se escribe en un log
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"From = {From}, SmtpHost = {SmtpHost}, SmtpPort = {SmtpPort}, SmtpUser = {SmtpUser}, ");
        builder.Append($"SmtpEnableSsl = {SmtpEnableSsl}, PickupDirectory = {PickupDirectory}, Provider = {Provider}");
        return true;
    }
}

/// <summary>SMTP (o, sin servidor, archivos .eml en <see cref="EmailOptions.PickupDirectory"/>) con System.Net.Mail.</summary>
internal sealed class SmtpEmailTransport(EmailOptions options) : IEmailTransport
{
    public async Task DeliverAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var mail = new MailMessage
        {
            From = new MailAddress(options.From),
            Subject = message.Subject,
            SubjectEncoding = Encoding.UTF8,
            Body = message.TextBody,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false,
        };
        mail.To.Add(message.To);
        if (message.HtmlBody is not null)
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.HtmlBody, Encoding.UTF8, "text/html"));

        using var client = CreateClient();
        await client.SendMailAsync(mail, cancellationToken);
    }

    private SmtpClient CreateClient()
    {
        if (options.SmtpHost is null)
        {
            Directory.CreateDirectory(options.PickupDirectory!);
            return new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = Path.GetFullPath(options.PickupDirectory!),
            };
        }

        return new SmtpClient(options.SmtpHost, options.SmtpPort)
        {
            EnableSsl = options.SmtpEnableSsl,
            Credentials = options.SmtpUser is null ? null : new NetworkCredential(options.SmtpUser, options.SmtpPassword),
        };
    }
}

/// <summary>Sin servidor ni carpeta configurados: solo deja constancia en el log (sin el cuerpo, que puede traer enlaces privados).</summary>
internal sealed class LogEmailTransport(ILogger<LogEmailTransport> logger) : IEmailTransport
{
    public Task DeliverAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        logger.LogEmailNotConfigured(message.Subject);
        return Task.CompletedTask;
    }
}
