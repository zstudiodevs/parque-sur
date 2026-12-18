using ParqueSur.Billing.Domain.Constants;
using ParqueSur.Billing.Domain.Exceptions;
using ParqueSur.Shared.Text;

namespace ParqueSur.Billing.Domain.Entities;

internal static class Amounts
{
    public static void EnsurePrecision(decimal amount)
    {
        if (decimal.Round(amount, BillingConstants.AmountScale) != amount)
            throw new AmountPrecisionException(amount);
    }
}

internal static class Reasons
{
    /// <summary>El motivo de una anulación: obligatorio y con largo máximo.</summary>
    public static string Require(string? reason)
    {
        var text = TextRules.FreeText(reason);
        if (text.Length == 0)
            throw new VoidReasonNullOrEmptyException(reason);
        if (text.Length > BillingConstants.VoidReasonMaxLength)
            throw new VoidReasonMaxLengthException(text);
        return text;
    }
}

/// <summary>Marca de que las cuotas de un mes ya se generaron (el proceso mensual las genera una sola vez).</summary>
internal class BillingPeriod
{
    /// <summary>Primer día del mes.</summary>
    public DateOnly Month { get; private set; }

    public int ChargeCount { get; private set; }
    public DateTime GeneratedAt { get; private set; }

    private BillingPeriod() { }

    internal static BillingPeriod Create(DateOnly month, int chargeCount, DateTime now)
    {
        if (month.Day != 1)
            throw new BillingMonthInvalidException(month);
        return new BillingPeriod { Month = month, ChargeCount = chargeCount, GeneratedAt = now };
    }
}
