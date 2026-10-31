using ParqueSur.Billing.Application.Notifications;
using ParqueSur.Billing.Contracts;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Shared.Infrastructure.Jobs;
using ParqueSur.Shared.Time;

namespace ParqueSur.Billing.Application.Jobs;

/// <summary>
/// Avisa a cada titular la cuota del mes en cuanto se genera (y las que un Admin genera a mano después): monto, vencimiento
/// y lo que debe de meses anteriores. Una sola vez por cuota (<c>ReminderSentAt</c>), aunque se reinicie la API; las que
/// ya vencieron sin avisar (p. ej. la API estuvo caída hasta pasado el 10) no se avisan con un vencimiento pasado.
/// </summary>
internal class DuesRemindersJob(IBillingRepository billingRepository, BillingNotifier notifier, ClubClock clock) : IRecurringJob
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var reminders = await billingRepository.GetDueReminders(BillingMonth.Of(today), today, cancellationToken);
        if (reminders.Count == 0)
            return 0;

        await notifier.DuesRemindersAsync(reminders, cancellationToken);
        await billingRepository.MarkReminded([.. reminders.Select(r => r.ChargeId)], cancellationToken);
        return reminders.Count;
    }
}
