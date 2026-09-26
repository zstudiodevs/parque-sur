using Microsoft.Extensions.Logging;

namespace ParqueSur.Sports.Persistence.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 3001,
        Level = LogLevel.Information,
        Message = "Sport created with Id: {SportId}")]
    internal static partial void LogSportCreated(this ILogger logger, Guid sportId);

    [LoggerMessage(
        EventId = 3002,
        Level = LogLevel.Information,
        Message = "Sport updated with Id: {SportId}")]
    internal static partial void LogSportUpdated(this ILogger logger, Guid sportId);

    [LoggerMessage(
        EventId = 3003,
        Level = LogLevel.Information,
        Message = "Category {CategoryId} saved for sport Id: {SportId}")]
    internal static partial void LogCategorySaved(this ILogger logger, Guid categoryId, Guid sportId);

    [LoggerMessage(
        EventId = 3004,
        Level = LogLevel.Information,
        Message = "Fee {FeeId} added for sport Id: {SportId}, valid from {ValidFrom}")]
    internal static partial void LogSportFeeAdded(this ILogger logger, Guid feeId, Guid sportId, DateOnly validFrom);

    [LoggerMessage(
        EventId = 3005,
        Level = LogLevel.Information,
        Message = "Fee {FeeId} removed for sport Id: {SportId}")]
    internal static partial void LogSportFeeRemoved(this ILogger logger, Guid feeId, Guid sportId);
}
