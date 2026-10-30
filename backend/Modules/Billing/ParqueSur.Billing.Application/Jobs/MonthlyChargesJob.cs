using ParqueSur.Billing.Application.Services;
using ParqueSur.Billing.Contracts;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Members.Contracts.Billing;
using ParqueSur.Shared.Infrastructure.Jobs;
using ParqueSur.Shared.Time;

namespace ParqueSur.Billing.Application.Jobs;

/// <summary>
/// Genera las cuotas del mes en curso (en la fecha del club) para las afiliaciones activas, con las cuotas vigentes. Cada
/// mes se genera una sola vez (<c>Billing.Periods</c>): si la API estaba caída el día 1, lo hace en cuanto arranca. Las
/// afiliaciones que se activan después empiezan a pagar el mes siguiente (o un Admin les genera la cuota a mano).
/// </summary>
internal class MonthlyChargesJob(IBillingRepository billingRepository, IMembershipFees membershipFees, ClubClock clock) : IRecurringJob
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var month = BillingMonth.Of(clock.Today);
        if (await billingRepository.IsPeriodGenerated(month, cancellationToken))
            return 0;

        var fees = await membershipFees.GetActive(cancellationToken);
        return await billingRepository.GeneratePeriod(month, [.. fees.Select(BillingService.ToNewCharge)], cancellationToken);
    }
}
