using ParqueSur.Schedule.Application.Notifications;
using ParqueSur.Schedule.Application.Services;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Shared.Infrastructure.Jobs;
using ParqueSur.Shared.Time;

namespace ParqueSur.Schedule.Application.Jobs;

/// <summary>
/// Recuerda los partidos a los citados: desde las <see cref="ReminderHour"/> del club, los de mañana; y enseguida, los
/// de hoy que todavía no se recordaron (p. ej. los programados a última hora). Cada partido se recuerda una sola vez
/// (<c>ReminderSentAt</c>), así que el proceso puede correr seguido.
/// </summary>
internal class MatchRemindersJob(
    IMatchesRepository matchesRepository,
    MatchEnricher enricher,
    ScheduleNotifier notifier,
    ClubClock clock) : IRecurringJob
{
    /// <summary>Hora del club a partir de la cual se recuerdan los partidos del día siguiente.</summary>
    public const int ReminderHour = 18;

    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var today = clock.Today;
        var tomorrow = clock.StartOfDayUtc(today.AddDays(1));
        var until = clock.ToClubTime(now).Hour >= ReminderHour ? clock.StartOfDayUtc(today.AddDays(2)) : tomorrow;

        var due = await matchesRepository.GetDueForReminder(now, until, cancellationToken);
        if (due.Count == 0)
            return 0;

        var enriched = await enricher.EnrichAsync(due, [], cancellationToken);
        foreach (var match in due)
        {
            await notifier.RemindAsync(enriched.ToDto(match, canManage: false), enriched.Members, isToday: match.StartsAt < tomorrow);
            await matchesRepository.MarkReminded(match.Id, cancellationToken);
        }
        return due.Count;
    }
}
