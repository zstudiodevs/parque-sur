using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Billing.Application.Exceptions;

/// <summary>El usuario nunca tuvo una afiliación: no tiene estado de cuenta.</summary>
internal class BillingNoMembershipException(Guid userId)
    : NotFoundException($"User '{userId}' has no membership.")
{
    public Guid Value { get; } = userId;
}

/// <summary>El estado de cuenta lo ve el titular de la afiliación (es quien paga).</summary>
internal class BillingNotHolderException(Guid membershipId)
    : ForbiddenException($"Only the holder can see the account of membership '{membershipId}'.")
{
    public Guid Value { get; } = membershipId;
}

/// <summary>Solo se generan cuotas para afiliaciones activas o suspendidas.</summary>
internal class MembershipNotBillableException(MembershipStatus status)
    : DomainException($"A membership in status {status} cannot be billed.")
{
    public MembershipStatus Value { get; } = status;
}

/// <summary>El mes llega como <c>yyyy-MM</c>.</summary>
internal class BillingMonthFormatException(string? value)
    : DomainException($"The month must have the format yyyy-MM. Provided value: {value}")
{
    public string? Value { get; } = value;
}

/// <summary>No se generan cuotas de meses que todavía no empezaron.</summary>
internal class ChargeMonthInFutureException(string value)
    : DomainException($"The month {value} has not started yet.")
{
    public string Value { get; } = value;
}
