using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Domain.Exceptions;

internal class NotificationTypeInvalidException(NotificationType value)
    : DomainException($"The notification type is not valid. Provided value: {value}")
{
    public NotificationType Value { get; } = value;
}
