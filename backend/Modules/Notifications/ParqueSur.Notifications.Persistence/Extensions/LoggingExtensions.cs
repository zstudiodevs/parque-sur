using Microsoft.Extensions.Logging;

namespace ParqueSur.Notifications.Persistence.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 8001,
        Level = LogLevel.Information,
        Message = "{Count} notifications saved")]
    internal static partial void LogNotificationsSaved(this ILogger logger, int count);

    [LoggerMessage(
        EventId = 8002,
        Level = LogLevel.Information,
        Message = "{Count} notifications of user {UserId} marked as read")]
    internal static partial void LogNotificationsMarkedRead(this ILogger logger, int count, Guid userId);

    [LoggerMessage(
        EventId = 8003,
        Level = LogLevel.Information,
        Message = "{Count} old notifications deleted")]
    internal static partial void LogNotificationsDeleted(this ILogger logger, int count);
}
