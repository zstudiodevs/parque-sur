using Microsoft.Extensions.Logging;
using ParqueSur.Schedule.Contracts.Enums;

namespace ParqueSur.Schedule.Persistence.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 10001,
        Level = LogLevel.Information,
        Message = "Match {MatchId} saved for category {CategoryId} with {CallupCount} callups")]
    internal static partial void LogMatchSaved(this ILogger logger, Guid matchId, Guid categoryId, int callupCount);

    [LoggerMessage(
        EventId = 10002,
        Level = LogLevel.Information,
        Message = "Match {MatchId} cancelled")]
    internal static partial void LogMatchCancelled(this ILogger logger, Guid matchId);

    [LoggerMessage(
        EventId = 10003,
        Level = LogLevel.Information,
        Message = "Member {MemberId} responded {Response} to match {MatchId}")]
    internal static partial void LogCallupResponded(this ILogger logger, Guid memberId, CallupResponse response, Guid matchId);

    [LoggerMessage(
        EventId = 10004,
        Level = LogLevel.Information,
        Message = "Training schedule {SlotId} saved for category {CategoryId}")]
    internal static partial void LogTrainingSlotSaved(this ILogger logger, Guid slotId, Guid categoryId);

    [LoggerMessage(
        EventId = 10005,
        Level = LogLevel.Information,
        Message = "Training schedule {SlotId} deleted")]
    internal static partial void LogTrainingSlotDeleted(this ILogger logger, Guid slotId);

    [LoggerMessage(
        EventId = 10006,
        Level = LogLevel.Information,
        Message = "Sport event {EventId} saved for sport {SportId}")]
    internal static partial void LogSportEventSaved(this ILogger logger, Guid eventId, Guid sportId);

    [LoggerMessage(
        EventId = 10007,
        Level = LogLevel.Information,
        Message = "Sport event {EventId} cancelled")]
    internal static partial void LogSportEventCancelled(this ILogger logger, Guid eventId);

    [LoggerMessage(
        EventId = 10008,
        Level = LogLevel.Information,
        Message = "Member {MemberId} responded {Response} to sport event {EventId}")]
    internal static partial void LogSportEventResponded(this ILogger logger, Guid memberId, CallupResponse response, Guid eventId);
}
