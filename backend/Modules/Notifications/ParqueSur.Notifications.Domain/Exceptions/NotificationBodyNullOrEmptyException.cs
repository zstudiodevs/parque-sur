using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Domain.Exceptions;

internal class NotificationBodyNullOrEmptyException(string value)
    : DomainException($"A notification body is required. Provided value: {value}")
{
    public string Value { get; } = value;
}
