using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Domain.Exceptions;

internal class NotificationUserIdEmptyException(Guid value)
    : DomainException($"A notification requires a recipient user. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
