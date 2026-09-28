using ParqueSur.Notifications.Contracts.Dtos;

namespace ParqueSur.Notifications.Contracts.Publishing;

/// <summary>
/// Entrega en tiempo real de una notificación ya guardada (la implementa la API con SignalR). Sin API, Application
/// registra una que no hace nada.
/// </summary>
public interface INotificationPusher
{
    Task PushAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken);
}
