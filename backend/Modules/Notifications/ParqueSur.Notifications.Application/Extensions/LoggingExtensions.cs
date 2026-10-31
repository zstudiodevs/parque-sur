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

    [LoggerMessage(
        EventId = 9004,
        Level = LogLevel.Information,
        Message = "Email sent: {Subject}")]
    internal static partial void LogEmailSent(this ILogger logger, string subject);

    [LoggerMessage(
        EventId = 9005,
        Level = LogLevel.Error,
        Message = "Email could not be sent after {Attempts} attempts: {Subject}")]
    internal static partial void LogEmailFailed(this ILogger logger, string subject, int attempts, Exception exception);

    [LoggerMessage(
        EventId = 9006,
        Level = LogLevel.Warning,
        Message = "Email not sent (no SMTP server or pickup directory configured): {Subject}")]
    internal static partial void LogEmailNotConfigured(this ILogger logger, string subject);

    [LoggerMessage(
        EventId = 9007,
        Level = LogLevel.Error,
        Message = "Emails or WhatsApp messages for {Count} notifications could not be queued")]
    internal static partial void LogNotificationEmailsFailed(this ILogger logger, int count, Exception exception);

    [LoggerMessage(
        EventId = 9008,
        Level = LogLevel.Information,
        Message = "WhatsApp message sent")]
    internal static partial void LogWhatsAppSent(this ILogger logger);

    [LoggerMessage(
        EventId = 9009,
        Level = LogLevel.Error,
        Message = "WhatsApp message could not be sent after {Attempts} attempts")]
    internal static partial void LogWhatsAppFailed(this ILogger logger, int attempts, Exception exception);

    [LoggerMessage(
        EventId = 9010,
        Level = LogLevel.Warning,
        Message = "WhatsApp message not sent (no provider or pickup directory configured)")]
    internal static partial void LogWhatsAppNotConfigured(this ILogger logger);
}
