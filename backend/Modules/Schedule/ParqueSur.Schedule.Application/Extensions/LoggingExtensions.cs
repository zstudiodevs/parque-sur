using Microsoft.Extensions.Logging;

namespace ParqueSur.Schedule.Application.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 11001,
        Level = LogLevel.Warning,
        Message = "Schedule operation {Operation} failed for {Target}")]
    internal static partial void LogMatchesOperationFailed(this ILogger logger, string operation, Guid? target, Exception exception);

    [LoggerMessage(
        EventId = 11002,
        Level = LogLevel.Error,
        Message = "Notifications for operation {Operation} could not be built or published")]
    internal static partial void LogNotificationsFailed(this ILogger logger, string operation, Exception exception);
}
