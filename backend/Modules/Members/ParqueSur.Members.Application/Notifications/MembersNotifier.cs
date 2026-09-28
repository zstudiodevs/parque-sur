using Microsoft.Extensions.Logging;
using ParqueSur.Members.Application.Extensions;
using ParqueSur.Notifications.Contracts.Publishing;

namespace ParqueSur.Members.Application.Notifications;

/// <summary>
/// Publica las notificaciones de una operación de Members que ya se guardó. No avisa a quien hizo la acción, y nunca
/// hace fallar la operación: si armar o publicar las notificaciones falla, se registra y se sigue.
/// </summary>
internal class MembersNotifier(ILogger<MembersNotifier> logger, INotificationPublisher publisher)
{
    /// <param name="build">Arma las notificaciones (se evalúa aquí, dentro del try).</param>
    /// <param name="actorUserId">Quien hizo la acción, si se sabe: no se le avisa lo que él mismo hizo.</param>
    public Task NotifyAsync(string operation, Func<IEnumerable<NewNotification>> build, Guid? actorUserId) =>
        NotifyAsync(operation, () => Task.FromResult(build()), actorUserId);

    /// <param name="build">Arma las notificaciones, p. ej. tras completar datos de otros módulos.</param>
    /// <param name="actorUserId">Quien hizo la acción, si se sabe: no se le avisa lo que él mismo hizo.</param>
    public async Task NotifyAsync(string operation, Func<Task<IEnumerable<NewNotification>>> build, Guid? actorUserId)
    {
        try
        {
            var notifications = (await build())
                .Where(n => n.UserId != actorUserId)
                .DistinctBy(n => (n.UserId, n.Type, n.Title))
                .ToList();

            // La operación ya se guardó: aunque el cliente se desconecte, las notificaciones se guardan igual
            await publisher.PublishAsync(notifications, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogNotificationsFailed(operation, ex);
        }
    }
}
