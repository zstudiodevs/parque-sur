using Microsoft.AspNetCore.SignalR;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Publishing;

namespace ParqueSur.API.Realtime;

/// <summary>Envía la notificación a todas las conexiones abiertas del usuario (si no tiene ninguna, no pasa nada).</summary>
internal sealed class SignalRNotificationPusher(IHubContext<NotificationsHub> hub) : INotificationPusher
{
    public Task PushAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken) =>
        hub.Clients.User(userId.ToString()).SendAsync(NotificationsHub.NotificationCreated, notification, cancellationToken);
}
