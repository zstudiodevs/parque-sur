using Microsoft.Extensions.Logging;

namespace ParqueSur.Users.Application.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 2001,
        Level = LogLevel.Warning,
        Message = "User creation failed for email: {Email}")]
    internal static partial void LogUserCreationFailed(this ILogger logger, string email, Exception exception);
}
