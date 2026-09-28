using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Publishing;

namespace ParqueSur.Notifications.Application.Publishing;

/// <summary>Sin tiempo real (p. ej. fuera de la API): la notificación queda guardada y se ve al consultarlas.</summary>
internal sealed class NullNotificationPusher : INotificationPusher
{
    public Task PushAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken) => Task.CompletedTask;
}
