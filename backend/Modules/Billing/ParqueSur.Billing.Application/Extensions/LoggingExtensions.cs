using Microsoft.Extensions.Logging;

namespace ParqueSur.Billing.Application.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 14001,
        Level = LogLevel.Warning,
        Message = "Billing operation {Operation} failed for {Target}")]
    internal static partial void LogBillingOperationFailed(this ILogger logger, string operation, Guid? target, Exception exception);

    [LoggerMessage(
        EventId = 14002,
        Level = LogLevel.Error,
        Message = "Notifications for operation {Operation} could not be built or published")]
    internal static partial void LogNotificationsFailed(this ILogger logger, string operation, Exception exception);
}
