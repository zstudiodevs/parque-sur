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
}
