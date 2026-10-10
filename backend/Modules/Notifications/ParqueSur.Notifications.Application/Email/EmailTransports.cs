using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Application.Extensions;
using ParqueSur.Notifications.Contracts.Email;

namespace ParqueSur.Notifications.Application.Email;

/// <summary>
/// Configuración del envío de emails (sección <c>Email</c>): con <c>Smtp:Host</c> se manda por SMTP; si no, con
/// <c>PickupDirectory</c> se guarda cada email como un archivo .eml en esa carpeta (desarrollo); si tampoco, solo se
/// registra en el log.
/// </summary>
internal sealed record EmailOptions(
    string From,
    string? SmtpHost,
    int SmtpPort,
    string? SmtpUser,
    string? SmtpPassword,
    bool SmtpEnableSsl,
    string? PickupDirectory)
{
    public const string DefaultFrom = "Club Parque Sur <no-reply@parquesur.test>";

    public static EmailOptions Read(IConfiguration configuration) => new(
        NotBlank(configuration["Email:From"]) ?? DefaultFrom,
        NotBlank(configuration["Email:Smtp:Host"]),
        int.TryParse(configuration["Email:Smtp:Port"], out var port) ? port : 587,
        NotBlank(configuration["Email:Smtp:User"]),
        NotBlank(configuration["Email:Smtp:Password"]),
        !bool.TryParse(configuration["Email:Smtp:EnableSsl"], out var ssl) || ssl,
        NotBlank(configuration["Email:PickupDirectory"]));

    private static string? NotBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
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
