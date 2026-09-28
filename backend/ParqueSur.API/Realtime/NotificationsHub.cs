using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ParqueSur.API.Realtime;

/// <summary>
/// Canal en tiempo real de las notificaciones: el servidor envía <see cref="NotificationCreated"/> a las conexiones
/// del usuario (por el claim <c>sub</c>, ver <see cref="SubClaimUserIdProvider"/>). El cliente no llama a ningún método.
/// </summary>
[Authorize]
public class NotificationsHub : Hub
{
    public const string Path = "/api/hubs/notifications";

    /// <summary>Evento con un <c>NotificationDto</c> recién guardado.</summary>
    public const string NotificationCreated = "notificationCreated";
}
