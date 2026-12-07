using Microsoft.Extensions.Logging;
using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.Members.Persistence.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 5001,
        Level = LogLevel.Information,
        Message = "Plan saved with Id: {PlanId}")]
    internal static partial void LogPlanSaved(this ILogger logger, Guid planId);

    [LoggerMessage(
        EventId = 5002,
        Level = LogLevel.Information,
        Message = "Fee {FeeId} added for plan Id: {PlanId}, valid from {ValidFrom}")]
    internal static partial void LogPlanFeeAdded(this ILogger logger, Guid feeId, Guid planId, DateOnly validFrom);

    [LoggerMessage(
        EventId = 5003,
        Level = LogLevel.Information,
        Message = "Fee {FeeId} removed for plan Id: {PlanId}")]
    internal static partial void LogPlanFeeRemoved(this ILogger logger, Guid feeId, Guid planId);

    [LoggerMessage(
        EventId = 5004,
        Level = LogLevel.Information,
        Message = "Membership {MembershipId} created with status {Status}")]
    internal static partial void LogMembershipCreated(this ILogger logger, Guid membershipId, MembershipStatus status);

    [LoggerMessage(
        EventId = 5005,
        Level = LogLevel.Information,
        Message = "Membership {MembershipId} changed to status {Status}")]
    internal static partial void LogMembershipStatusChanged(this ILogger logger, Guid membershipId, MembershipStatus status);

    [LoggerMessage(
        EventId = 5006,
        Level = LogLevel.Information,
        Message = "Member {MemberId} of membership {MembershipId} changed to status {Status}")]
    internal static partial void LogMemberStatusChanged(this ILogger logger, Guid memberId, Guid membershipId, MemberStatus status);

    [LoggerMessage(
        EventId = 5007,
        Level = LogLevel.Information,
        Message = "Enrollment {EnrollmentId} of membership {MembershipId} changed to status {Status}")]
    internal static partial void LogEnrollmentStatusChanged(this ILogger logger, Guid enrollmentId, Guid membershipId, EnrollmentStatus status);

    [LoggerMessage(
        EventId = 5008,
        Level = LogLevel.Information,
        Message = "Coach assignment {AssignmentId} created for member {MemberId} in category {CategoryId}")]
    internal static partial void LogCoachAssigned(this ILogger logger, Guid assignmentId, Guid memberId, Guid categoryId);

    [LoggerMessage(
        EventId = 5009,
        Level = LogLevel.Information,
        Message = "Coach assignment {AssignmentId} ended")]
    internal static partial void LogCoachAssignmentEnded(this ILogger logger, Guid assignmentId);

    [LoggerMessage(
        EventId = 5010,
        Level = LogLevel.Information,
        Message = "Committee assignment {AssignmentId} created for member {MemberId} in sport {SportId}")]
    internal static partial void LogCommitteeAssigned(this ILogger logger, Guid assignmentId, Guid memberId, Guid sportId);

    [LoggerMessage(
        EventId = 5011,
        Level = LogLevel.Information,
        Message = "Committee assignment {AssignmentId} ended")]
    internal static partial void LogCommitteeAssignmentEnded(this ILogger logger, Guid assignmentId);
}
