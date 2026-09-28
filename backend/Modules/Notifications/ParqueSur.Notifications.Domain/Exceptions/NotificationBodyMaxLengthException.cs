using ParqueSur.Notifications.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Domain.Exceptions;

internal class NotificationBodyMaxLengthException(string value)
    : DomainException($"The notification body must have at most {NotificationConstants.BodyMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
