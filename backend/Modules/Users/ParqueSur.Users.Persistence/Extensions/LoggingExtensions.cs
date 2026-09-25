using Microsoft.Extensions.Logging;

namespace ParqueSur.Users.Persistence.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "User created successfully with Id: {UserId}")]
    internal static partial void LogUserCreated(this ILogger logger, Guid userId);
}
