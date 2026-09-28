using ParqueSur.Notifications.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Domain.Exceptions;

internal class NotificationLinkMaxLengthException(string value)
    : DomainException($"The notification link must have at most {NotificationConstants.LinkMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
