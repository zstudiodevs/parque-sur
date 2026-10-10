using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Notifications.Domain.Entities;
using ParqueSur.Notifications.Persistence.Exceptions;
using ParqueSur.Notifications.Persistence.Extensions;
using ParqueSur.Notifications.Persistence.Mappings;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.Time;

namespace ParqueSur.Notifications.Persistence;

internal class NotificationsRepository(
    ILogger<NotificationsRepository> logger,
    NotificationsDbContext dbContext,
    ClubClock clock) : INotificationsRepository
{
    private const int MaxPageSize = 100;

    public async Task<IReadOnlyList<NotificationDto>> Add(
        IReadOnlyCollection<NewNotification> notifications, CancellationToken cancellationToken)
    {
        var entities = notifications
            .Select(n => Notification.Create(n.UserId, n.Type, n.Title, n.Body, n.Link))
            .ToList();
        if (entities.Count == 0)
            return [];

        dbContext.Notifications.AddRange(entities);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogNotificationsSaved(entities.Count);
        return entities.Select(n => n.ToDto()).ToList();
    }

    public async Task<PagedResult<NotificationDto>> GetPage(
        Guid userId, bool unreadOnly, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = dbContext.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        if (unreadOnly)
            query = query.Where(n => n.ReadAt == null);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenBy(n => n.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>(items.Select(n => n.ToDto()).ToList(), total, page, pageSize);
    }

    public Task<int> CountUnread(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, cancellationToken);

    public async Task<NotificationDto> MarkRead(Guid userId, Guid notificationId, CancellationToken cancellationToken)
    {
        // La de otro usuario no existe para él: 404 (no 403, para no revelar que existe)
        var notification = await dbContext.Notifications
            .SingleOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, cancellationToken)
            ?? throw new NotificationNotFoundException(notificationId);

        if (!notification.IsRead)
        {
            notification.MarkRead(clock.UtcNow);
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogNotificationsMarkedRead(1, userId);
        }

        return notification.ToDto();
    }

    public async Task<int> MarkAllRead(Guid userId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var count = await dbContext.Notifications
            .Where(n => n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), cancellationToken);

        if (count > 0)
            logger.LogNotificationsMarkedRead(count, userId);
        return count;
    }

    public async Task<int> DeleteOld(DateTime readBefore, DateTime anyBefore, CancellationToken cancellationToken)
    {
        var count = await dbContext.Notifications
            .Where(n => (n.ReadAt != null && n.CreatedAt < readBefore) || n.CreatedAt < anyBefore)
            .ExecuteDeleteAsync(cancellationToken);

        if (count > 0)
            logger.LogNotificationsDeleted(count);
        return count;
    }
}
