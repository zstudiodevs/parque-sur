using Microsoft.Extensions.Logging;

namespace ParqueSur.Users.Application.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 2001,
        Level = LogLevel.Warning,
        Message = "User creation failed for email: {Email}")]
    internal static partial void LogUserCreationFailed(this ILogger logger, string email, Exception exception);

    [LoggerMessage(
        EventId = 2002,
        Level = LogLevel.Warning,
        Message = "Get user failed for Id: {UserId}")]
    internal static partial void LogGetUserFailed(this ILogger logger, Guid userId, Exception exception);

    [LoggerMessage(
        EventId = 2003,
        Level = LogLevel.Warning,
        Message = "Login failed for email: {Email}")]
    internal static partial void LogLoginFailed(this ILogger logger, string email, Exception exception);

    [LoggerMessage(
        EventId = 2004,
        Level = LogLevel.Warning,
        Message = "Refresh token failed")]
    internal static partial void LogRefreshFailed(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 2005,
        Level = LogLevel.Warning,
        Message = "Logout failed for user Id: {UserId}")]
    internal static partial void LogLogoutFailed(this ILogger logger, Guid userId, Exception exception);

    [LoggerMessage(
        EventId = 2006,
        Level = LogLevel.Warning,
        Message = "Change password failed for user Id: {UserId}")]
    internal static partial void LogChangePasswordFailed(this ILogger logger, Guid userId, Exception exception);

    [LoggerMessage(
        EventId = 2007,
        Level = LogLevel.Warning,
        Message = "Update profile failed for user Id: {UserId}")]
    internal static partial void LogUpdateProfileFailed(this ILogger logger, Guid userId, Exception exception);

    [LoggerMessage(
        EventId = 2008,
        Level = LogLevel.Error,
        Message = "Forgot password failed")]
    internal static partial void LogForgotPasswordFailed(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 2009,
        Level = LogLevel.Warning,
        Message = "Reset password failed")]
    internal static partial void LogResetPasswordFailed(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 2010,
        Level = LogLevel.Warning,
        Message = "Set WhatsApp consent failed for user Id: {UserId}")]
    internal static partial void LogSetWhatsAppConsentFailed(this ILogger logger, Guid userId, Exception exception);

    [LoggerMessage(
        EventId = 2011,
        Level = LogLevel.Warning,
        Message = "Staff role change failed")]
    internal static partial void LogStaffRoleChangeFailed(this ILogger logger, Exception exception);
}
