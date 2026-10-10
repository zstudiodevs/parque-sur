using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.Notifications.Contracts.Repositories;

/// <summary>Notificaciones de cada usuario. Un usuario solo ve y marca las suyas.</summary>
public interface INotificationsRepository
{
    /// <summary>Guarda las notificaciones y las devuelve en el mismo orden.</summary>
    Task<IReadOnlyList<NotificationDto>> Add(IReadOnlyCollection<NewNotification> notifications, CancellationToken cancellationToken);

    /// <summary>Más recientes primero.</summary>
    Task<PagedResult<NotificationDto>> GetPage(Guid userId, bool unreadOnly, int page, int pageSize, CancellationToken cancellationToken);

    Task<int> CountUnread(Guid userId, CancellationToken cancellationToken);

    /// <summary>Marca como leída una notificación del usuario (idempotente); la de otro usuario no existe para él.</summary>
    Task<NotificationDto> MarkRead(Guid userId, Guid notificationId, CancellationToken cancellationToken);

    /// <summary>Marca como leídas todas las del usuario; devuelve cuántas cambió.</summary>
    Task<int> MarkAllRead(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Borra las leídas creadas antes de <paramref name="readBefore"/> y todas (leídas o no) creadas antes de
    /// <paramref name="anyBefore"/>; devuelve cuántas borró.
    /// </summary>
    Task<int> DeleteOld(DateTime readBefore, DateTime anyBefore, CancellationToken cancellationToken);
}
