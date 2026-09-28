using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Domain.Exceptions;

internal class NotificationTitleNullOrEmptyException(string value)
    : DomainException($"A notification title is required. Provided value: {value}")
{
    public string Value { get; } = value;
}
