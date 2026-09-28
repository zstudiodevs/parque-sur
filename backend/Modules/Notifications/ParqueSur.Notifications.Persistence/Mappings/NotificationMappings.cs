using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Domain.Entities;

namespace ParqueSur.Notifications.Persistence.Mappings;

internal static class NotificationMappings
{
    public static NotificationDto ToDto(this Notification notification) => new(
        notification.Id,
        notification.Type,
        notification.Title,
        notification.Body,
        notification.Link,
        notification.CreatedAt,
        notification.ReadAt);
}
