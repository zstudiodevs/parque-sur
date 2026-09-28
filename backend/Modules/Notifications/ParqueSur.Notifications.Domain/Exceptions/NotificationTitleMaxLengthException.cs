using ParqueSur.Notifications.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Domain.Exceptions;

internal class NotificationTitleMaxLengthException(string value)
    : DomainException($"The notification title must have at most {NotificationConstants.TitleMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
