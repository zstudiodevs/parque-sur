using Microsoft.Extensions.Logging;

namespace ParqueSur.Notifications.Application.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 9001,
        Level = LogLevel.Warning,
        Message = "Notifications operation {Operation} failed for user {UserId}")]
    internal static partial void LogNotificationsOperationFailed(this ILogger logger, string operation, Guid userId, Exception exception);

    [LoggerMessage(
        EventId = 9002,
        Level = LogLevel.Error,
        Message = "{Count} notifications could not be saved")]
    internal static partial void LogNotificationsNotSaved(this ILogger logger, int count, Exception exception);

    [LoggerMessage(
        EventId = 9003,
        Level = LogLevel.Warning,
        Message = "Notification {NotificationId} could not be pushed to user {UserId}")]
    internal static partial void LogNotificationNotPushed(this ILogger logger, Guid notificationId, Guid userId, Exception exception);
}
