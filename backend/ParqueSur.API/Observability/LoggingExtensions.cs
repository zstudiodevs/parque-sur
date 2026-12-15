namespace ParqueSur.API.Observability;

/// <summary>Logs de la API (EventId 7xxx; Users 1xxx/2xxx, Sports 3xxx/4xxx, Members 5xxx/6xxx).</summary>
internal static partial class LoggingExtensions
{
    [LoggerMessage(EventId = 7001, Level = LogLevel.Information, Message = "Request started {Method} {Path}")]
    internal static partial void LogRequestStarted(this ILogger logger, string method, string path);

    [LoggerMessage(EventId = 7002, Level = LogLevel.Information,
        Message = "Request finished {Method} {Path} with {StatusCode} in {ElapsedMilliseconds} ms (user {UserId})")]
    internal static partial void LogRequestFinished(
        this ILogger logger, string method, string path, int statusCode, double elapsedMilliseconds, string? userId);

    [LoggerMessage(EventId = 7003, Level = LogLevel.Warning,
        Message = "Invalid correlation id received ({Length} characters); a new one was generated")]
    internal static partial void LogInvalidCorrelationId(this ILogger logger, int length);

    [LoggerMessage(EventId = 7004, Level = LogLevel.Warning,
        Message = "Request to {Path} rejected by the rate limiter (client {ClientIp})")]
    internal static partial void LogRequestRateLimited(this ILogger logger, string path, string clientIp);
}
