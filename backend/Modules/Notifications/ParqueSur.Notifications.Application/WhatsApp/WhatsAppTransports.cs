using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Application.Extensions;
using ParqueSur.Notifications.Contracts.WhatsApp;
using ParqueSur.Shared.Time;

namespace ParqueSur.Notifications.Application.WhatsApp;

/// <summary>
/// Configuración del envío por WhatsApp (sección <c>WhatsApp</c>): con <c>PickupDirectory</c> cada mensaje queda como un
/// archivo de texto en esa carpeta (desarrollo y demo, mientras no esté la cuenta de Meta); si no, solo se registra en el log.
/// </summary>
internal sealed record WhatsAppOptions(string? PickupDirectory)
{
    public static WhatsAppOptions Read(IConfiguration configuration) =>
        new(string.IsNullOrWhiteSpace(configuration["WhatsApp:PickupDirectory"]) ? null : configuration["WhatsApp:PickupDirectory"]!.Trim());
}

/// <summary>Cada mensaje como un archivo .txt (destinatario y texto) en <see cref="WhatsAppOptions.PickupDirectory"/>.</summary>
internal sealed class FileWhatsAppTransport(WhatsAppOptions options, ClubClock clock) : IWhatsAppTransport
{
    public async Task DeliverAsync(WhatsAppMessage message, CancellationToken cancellationToken)
    {
        var directory = Path.GetFullPath(options.PickupDirectory!);
        Directory.CreateDirectory(directory);
        var name = $"{clock.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.txt";
        await File.WriteAllTextAsync(
            Path.Combine(directory, name), $"Para: {message.To}{Environment.NewLine}{Environment.NewLine}{message.Text}", Encoding.UTF8, cancellationToken);
    }
}

/// <summary>Sin carpeta configurada: solo deja constancia en el log (sin el texto ni el teléfono).</summary>
internal sealed class LogWhatsAppTransport(ILogger<LogWhatsAppTransport> logger) : IWhatsAppTransport
{
    public Task DeliverAsync(WhatsAppMessage message, CancellationToken cancellationToken)
    {
        logger.LogWhatsAppNotConfigured();
        return Task.CompletedTask;
    }
}
