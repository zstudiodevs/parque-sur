using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Application.Extensions;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Repositories;

namespace ParqueSur.Notifications.Application.Publishing;

/// <summary>
/// Guarda las notificaciones y después las envía en tiempo real. Se llama cuando la operación que las origina ya se
/// guardó (en otro DbContext, sin transacción común), así que nunca lanza: un fallo se registra y la operación sigue
/// siendo un éxito. Solo se propaga la cancelación.
/// </summary>
internal class NotificationPublisher(
    ILogger<NotificationPublisher> logger,
    INotificationsRepository notificationsRepository,
    INotificationPusher pusher) : INotificationPublisher
{
    public async Task PublishAsync(IReadOnlyCollection<NewNotification> notifications, CancellationToken cancellationToken)
    {
        if (notifications.Count == 0)
            return;

        IReadOnlyList<NotificationDto> saved;
        try
        {
            saved = await notificationsRepository.Add(notifications, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogNotificationsNotSaved(notifications.Count, ex);
            return;
        }

        foreach (var (notification, dto) in notifications.Zip(saved))
        {
            try
            {
                await pusher.PushAsync(notification.UserId, dto, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Ya está guardada: el usuario la verá al consultar sus notificaciones
                logger.LogNotificationNotPushed(dto.Id, notification.UserId, ex);
            }
        }
    }
}
