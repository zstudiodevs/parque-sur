using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Domain.Exceptions;

internal class NotificationLinkInvalidException(string value)
    : DomainException($"The notification link must be an internal path starting with '/'. Provided value: {value}")
{
    public string Value { get; } = value;
}
