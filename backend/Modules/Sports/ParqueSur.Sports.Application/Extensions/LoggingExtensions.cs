using Microsoft.Extensions.Logging;

namespace ParqueSur.Sports.Application.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 4001,
        Level = LogLevel.Warning,
        Message = "Sports operation {Operation} failed for sport Id: {SportId}")]
    internal static partial void LogSportsOperationFailed(this ILogger logger, string operation, Guid? sportId, Exception exception);
}
