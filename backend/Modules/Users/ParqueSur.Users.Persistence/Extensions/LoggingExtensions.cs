using Microsoft.Extensions.Logging;

namespace ParqueSur.Users.Persistence.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "User created successfully with Id: {UserId}")]
    internal static partial void LogUserCreated(this ILogger logger, Guid userId);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Information,
        Message = "User logged in with Id: {UserId}")]
    internal static partial void LogUserLoggedIn(this ILogger logger, Guid userId);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Information,
        Message = "User profile updated with Id: {UserId}")]
    internal static partial void LogUserProfileUpdated(this ILogger logger, Guid userId);

    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Information,
        Message = "Password changed for user Id: {UserId}")]
    internal static partial void LogPasswordChanged(this ILogger logger, Guid userId);

    [LoggerMessage(
        EventId = 1005,
        Level = LogLevel.Information,
        Message = "Refresh token rotated for user Id: {UserId}")]
    internal static partial void LogRefreshTokenRotated(this ILogger logger, Guid userId);

    [LoggerMessage(
        EventId = 1006,
        Level = LogLevel.Warning,
        Message = "Revoked refresh token reused for user Id: {UserId}. All refresh tokens revoked")]
    internal static partial void LogRefreshTokenReuseDetected(this ILogger logger, Guid userId);

    [LoggerMessage(
        EventId = 1007,
        Level = LogLevel.Information,
        Message = "{Count} refresh tokens revoked for user Id: {UserId}")]
    internal static partial void LogRefreshTokensRevoked(this ILogger logger, int count, Guid userId);

    [LoggerMessage(
        EventId = 1008,
        Level = LogLevel.Information,
        Message = "Role {Role} created")]
    internal static partial void LogRoleCreated(this ILogger logger, string role);

    [LoggerMessage(
        EventId = 1009,
        Level = LogLevel.Error,
        Message = "Identity seeding failed")]
    internal static partial void LogIdentitySeedFailed(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 1010,
        Level = LogLevel.Information,
        Message = "Password reset requested for user Id: {UserId}")]
    internal static partial void LogPasswordResetRequested(this ILogger logger, Guid userId);

    [LoggerMessage(
        EventId = 1011,
        Level = LogLevel.Information,
        Message = "Password reset skipped for user Id: {UserId}: another one was requested less than {MinInterval} ago")]
    internal static partial void LogPasswordResetThrottled(this ILogger logger, Guid userId, TimeSpan minInterval);

    [LoggerMessage(
        EventId = 1012,
        Level = LogLevel.Information,
        Message = "Password reset for user Id: {UserId}")]
    internal static partial void LogPasswordReset(this ILogger logger, Guid userId);

    [LoggerMessage(
        EventId = 1013,
        Level = LogLevel.Information,
        Message = "WhatsApp consent set to {Consent} for user Id: {UserId}")]
    internal static partial void LogWhatsAppConsentChanged(this ILogger logger, Guid userId, bool consent);

    [LoggerMessage(
        EventId = 1014,
        Level = LogLevel.Information,
        Message = "Role {Role} assigned to user Id: {UserId}")]
    internal static partial void LogStaffRoleAssigned(this ILogger logger, Guid userId, string role);

    [LoggerMessage(
        EventId = 1015,
        Level = LogLevel.Information,
        Message = "Role {Role} removed from user Id: {UserId}")]
    internal static partial void LogStaffRoleRemoved(this ILogger logger, Guid userId, string role);

    [LoggerMessage(
        EventId = 1016,
        Level = LogLevel.Warning,
        Message = "Account of user Id: {UserId} locked out until {LockoutEnd} after too many failed login attempts")]
    internal static partial void LogAccountLockedOut(this ILogger logger, Guid userId, DateTimeOffset? lockoutEnd);
}
