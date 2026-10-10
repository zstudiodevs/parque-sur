using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Shared.Infrastructure.Jobs;
using ParqueSur.Shared.Time;

namespace ParqueSur.Notifications.Application.Jobs;

/// <summary>
/// Borra las notificaciones viejas para que la tabla no crezca sin fin: las leídas a los
/// <see cref="ReadRetentionDays"/> días y cualquiera (aunque no se haya leído) a los <see cref="MaxRetentionDays"/>.
/// </summary>
internal class NotificationsCleanupJob(INotificationsRepository notificationsRepository, ClubClock clock) : IRecurringJob
{
    public const int ReadRetentionDays = 90;
    public const int MaxRetentionDays = 365;

    /// <summary>Cada cuánto corre (no hace falta más: solo borra lo que pasó el umbral).</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    public Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        return notificationsRepository.DeleteOld(now.AddDays(-ReadRetentionDays), now.AddDays(-MaxRetentionDays), cancellationToken);
    }
}
