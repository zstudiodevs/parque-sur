using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Application.Extensions;
using ParqueSur.Notifications.Contracts.WhatsApp;

namespace ParqueSur.Notifications.Application.WhatsApp;

/// <summary>
/// Envía los mensajes de la cola con el transporte configurado. Como los emails: si uno falla, lo reintenta un par de veces
/// con espera creciente y después lo descarta (queda en el log); la notificación en la app ya se guardó por su lado.
/// </summary>
internal sealed class WhatsAppDispatcher(WhatsAppQueue queue, IWhatsAppTransport transport, ILogger<WhatsAppDispatcher> logger)
    : BackgroundService
{
    public const int MaxAttempts = 3;

    /// <summary>Espera antes de cada reintento (se multiplica por el número de intento).</summary>
    internal TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
                await DeliverAsync(message, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // La aplicación se está deteniendo
        }
    }

    internal async Task DeliverAsync(WhatsAppMessage message, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await transport.DeliverAsync(message, cancellationToken);
                logger.LogWhatsAppSent();
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (attempt >= MaxAttempts)
                {
                    logger.LogWhatsAppFailed(attempt, ex);
                    return;
                }
                await Task.Delay(RetryDelay * attempt, cancellationToken);
            }
        }
    }
}
