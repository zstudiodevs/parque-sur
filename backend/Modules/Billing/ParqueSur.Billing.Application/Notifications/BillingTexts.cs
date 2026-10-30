using System.Globalization;
using ParqueSur.Billing.Contracts;

namespace ParqueSur.Billing.Application.Notifications;

/// <summary>Montos y meses como los lee el socio (el mismo formato servirá para los avisos por WhatsApp).</summary>
internal static class BillingTexts
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    /// <summary>"$ 42.000" o "$ 42.000,50".</summary>
    public static string Money(decimal amount) =>
        "$ " + amount.ToString(decimal.Truncate(amount) == amount ? "N0" : "N2", Culture);

    /// <summary>"octubre" (o "octubre 2025" si no es del año de <paramref name="currentYear"/>).</summary>
    public static string Month(string month, int currentYear) =>
        BillingMonth.TryParse(month, out var date) ? Month(date, currentYear) : month;

    public static string Month(DateOnly month, int currentYear)
    {
        var name = Culture.DateTimeFormat.GetMonthName(month.Month);
        return month.Year == currentYear ? name : $"{name} {month.Year}";
    }
}
