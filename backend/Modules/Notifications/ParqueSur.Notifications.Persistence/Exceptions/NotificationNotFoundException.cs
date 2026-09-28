using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Notifications.Persistence.Exceptions;

internal class NotificationNotFoundException(Guid value)
    : NotFoundException($"Notification '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
