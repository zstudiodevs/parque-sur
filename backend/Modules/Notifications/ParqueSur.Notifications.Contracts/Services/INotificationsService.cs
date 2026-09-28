using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Notifications.Contracts.Services;

/// <summary>Las notificaciones del usuario de la sesión.</summary>
public interface INotificationsService
{
    Task<OperationResult<PagedResult<NotificationDto>>> GetMineAsync(
        Guid userId, bool unreadOnly, int page, int pageSize, CancellationToken cancellationToken);
    Task<OperationResult<UnreadCountDto>> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken);
    Task<OperationResult<NotificationDto>> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken);
    Task<OperationResult<bool>> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken);
}
