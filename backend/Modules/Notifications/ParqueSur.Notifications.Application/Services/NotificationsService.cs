using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Application.Extensions;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Notifications.Application.Services;

internal class NotificationsService(
    ILogger<NotificationsService> logger,
    INotificationsRepository notificationsRepository) : INotificationsService
{
    public Task<OperationResult<PagedResult<NotificationDto>>> GetMineAsync(
        Guid userId, bool unreadOnly, int page, int pageSize, CancellationToken cancellationToken) =>
        Run(nameof(GetMineAsync), userId, () =>
            notificationsRepository.GetPage(userId, unreadOnly, page, pageSize, cancellationToken));

    public Task<OperationResult<UnreadCountDto>> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken) =>
        Run(nameof(GetUnreadCountAsync), userId, async () =>
            new UnreadCountDto(await notificationsRepository.CountUnread(userId, cancellationToken)));

    public Task<OperationResult<NotificationDto>> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken) =>
        Run(nameof(MarkReadAsync), userId, () =>
            notificationsRepository.MarkRead(userId, notificationId, cancellationToken));

    public Task<OperationResult<bool>> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken) =>
        Run(nameof(MarkAllReadAsync), userId, async () =>
        {
            await notificationsRepository.MarkAllRead(userId, cancellationToken);
            return true;
        });

    /// <summary>Ejecuta la operación y traduce las excepciones de dominio/persistencia a un resultado fallido.</summary>
    private async Task<OperationResult<T>> Run<T>(string operation, Guid userId, Func<Task<T>> action)
    {
        try
        {
            return OperationResult<T>.Success(await action());
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogNotificationsOperationFailed(operation, userId, ex);
            return OperationResult<T>.Failure(ex);
        }
    }
}
