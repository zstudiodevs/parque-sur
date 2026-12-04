using Microsoft.Extensions.Logging;

namespace ParqueSur.Members.Application.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 6001,
        Level = LogLevel.Warning,
        Message = "Plans operation {Operation} failed for plan Id: {PlanId}")]
    internal static partial void LogPlansOperationFailed(this ILogger logger, string operation, Guid? planId, Exception exception);

    [LoggerMessage(
        EventId = 6002,
        Level = LogLevel.Warning,
        Message = "Memberships operation {Operation} failed for {Target}")]
    internal static partial void LogMembershipsOperationFailed(this ILogger logger, string operation, Guid? target, Exception exception);

    [LoggerMessage(
        EventId = 6003,
        Level = LogLevel.Warning,
        Message = "Enrollments operation {Operation} failed for {Target}")]
    internal static partial void LogEnrollmentsOperationFailed(this ILogger logger, string operation, Guid? target, Exception exception);

    [LoggerMessage(
        EventId = 6004,
        Level = LogLevel.Warning,
        Message = "Coaches operation {Operation} failed for {Target}")]
    internal static partial void LogCoachesOperationFailed(this ILogger logger, string operation, Guid? target, Exception exception);

    [LoggerMessage(
        EventId = 6005,
        Level = LogLevel.Error,
        Message = "Notifications for operation {Operation} could not be built or published")]
    internal static partial void LogNotificationsFailed(this ILogger logger, string operation, Exception exception);

    [LoggerMessage(
        EventId = 6006,
        Level = LogLevel.Warning,
        Message = "Committees operation {Operation} failed for {Target}")]
    internal static partial void LogCommitteesOperationFailed(this ILogger logger, string operation, Guid? target, Exception exception);
}
