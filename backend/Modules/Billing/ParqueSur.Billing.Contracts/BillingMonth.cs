using System.Globalization;

namespace ParqueSur.Billing.Contracts;

/// <summary>Los meses de facturación: el primer día del mes (<see cref="DateOnly"/>) y su forma <c>yyyy-MM</c> en la API.</summary>
public static class BillingMonth
{
    public const string Format = "yyyy-MM";

    public static DateOnly Of(DateOnly date) => new(date.Year, date.Month, 1);

    public static string ToText(DateOnly month) => month.ToString(Format, CultureInfo.InvariantCulture);

    public static bool TryParse(string? text, out DateOnly month) =>
        DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out month);
}
