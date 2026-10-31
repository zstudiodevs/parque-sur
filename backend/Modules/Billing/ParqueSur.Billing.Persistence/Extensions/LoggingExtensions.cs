using Microsoft.Extensions.Logging;

namespace ParqueSur.Billing.Persistence.Extensions;

internal static partial class LoggingExtensions
{
    [LoggerMessage(
        EventId = 13001,
        Level = LogLevel.Information,
        Message = "Billing period {Month} generated with {ChargeCount} charges")]
    internal static partial void LogPeriodGenerated(this ILogger logger, string month, int chargeCount);

    [LoggerMessage(
        EventId = 13002,
        Level = LogLevel.Information,
        Message = "Charge {ChargeId} of {Month} created for membership {MembershipId}")]
    internal static partial void LogChargeCreated(this ILogger logger, Guid chargeId, string month, Guid membershipId);

    [LoggerMessage(
        EventId = 13003,
        Level = LogLevel.Information,
        Message = "Charge {ChargeId} voided")]
    internal static partial void LogChargeVoided(this ILogger logger, Guid chargeId);

    [LoggerMessage(
        EventId = 13004,
        Level = LogLevel.Information,
        Message = "Payment {PaymentId} of {Amount} registered for membership {MembershipId}")]
    internal static partial void LogPaymentRegistered(this ILogger logger, Guid paymentId, decimal amount, Guid membershipId);

    [LoggerMessage(
        EventId = 13005,
        Level = LogLevel.Information,
        Message = "Payment {PaymentId} voided")]
    internal static partial void LogPaymentVoided(this ILogger logger, Guid paymentId);

    [LoggerMessage(
        EventId = 13006,
        Level = LogLevel.Information,
        Message = "{Count} charges marked as reminded")]
    internal static partial void LogChargesReminded(this ILogger logger, int count);
}
