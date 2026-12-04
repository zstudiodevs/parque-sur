using Microsoft.Extensions.Logging;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Schedule.Application.Extensions;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Shared.Time;

namespace ParqueSur.Schedule.Application.Notifications;

/// <summary>
/// Avisos de los partidos (en español, como los ve el socio): citación, baja de la citación, cambios y suspensión. A cada
/// citado lo representa su cuenta o, si es un menor sin cuenta, el titular de su grupo. Se publican cuando la operación
/// ya se guardó: no se avisa a quien hizo la acción y un fallo solo se registra.
/// </summary>
internal class ScheduleNotifier(ILogger<ScheduleNotifier> logger, INotificationPublisher publisher, ClubClock clock)
{
    /// <summary>Lo que además se manda por email: citaciones, cambios, suspensiones y el recordatorio.</summary>
    public static readonly IReadOnlySet<NotificationType> EmailTypes = new HashSet<NotificationType>
    {
        NotificationType.MatchCallup,
        NotificationType.MatchChanged,
        NotificationType.MatchCancelled,
        NotificationType.MatchReminder,
        NotificationType.TrainingCancelled,
        NotificationType.SportEventCreated,
        NotificationType.SportEventChanged,
        NotificationType.SportEventCancelled,
    };

    private static readonly string[] Days = ["domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"];

    public Task CalledAsync(MatchDto match, IEnumerable<Guid> memberIds, IReadOnlyDictionary<Guid, MemberInfoDto> members, Guid actorUserId) =>
        NotifyAsync(nameof(CalledAsync), () => memberIds.Select(id => ForCallup(match, id, members, NotificationType.MatchCallup,
            (self, name) => self ? $"Te citaron: {Versus(match)}" : $"Citaron a {name}: {Versus(match)}",
            $"{match.SportName} · {Place(match)} · {When(match.StartsAt)}{Meet(match)}{Location(match)}. Confirma si vas.")), actorUserId);

    public Task UncalledAsync(MatchDto match, IEnumerable<Guid> memberIds, IReadOnlyDictionary<Guid, MemberInfoDto> members, Guid actorUserId) =>
        NotifyAsync(nameof(UncalledAsync), () => memberIds.Select(id => ForCallup(match, id, members, NotificationType.MatchCallupRemoved,
            (self, name) => self ? $"Ya no estás citado: {Versus(match)}" : $"{name} ya no está citado: {Versus(match)}",
            $"{match.SportName} · {When(match.StartsAt)}.")), actorUserId);

    public Task ChangedAsync(MatchDto match, IReadOnlyDictionary<Guid, MemberInfoDto> members, Guid actorUserId) =>
        NotifyAsync(nameof(ChangedAsync), () => match.Callups.Select(c => ForCallup(match, c.MemberId, members, NotificationType.MatchChanged,
            (_, _) => $"Cambió el partido: {Versus(match)}",
            $"{match.SportName} · {Place(match)} · ahora es el {When(match.StartsAt)}{Meet(match)}{Location(match)}.")), actorUserId);

    public Task CancelledAsync(MatchDto match, IReadOnlyDictionary<Guid, MemberInfoDto> members, Guid actorUserId) =>
        NotifyAsync(nameof(CancelledAsync), () => match.Callups.Select(c => ForCallup(match, c.MemberId, members, NotificationType.MatchCancelled,
            (_, _) => $"Se suspendió el partido: {Versus(match)}",
            $"{match.SportName} · era el {When(match.StartsAt)}.")), actorUserId);

    /// <summary>
    /// Recordatorio a los citados que no dijeron que no van (a los que no contestaron, se les pide que confirmen).
    /// <paramref name="isToday"/>: el partido es hoy (si no, mañana).
    /// </summary>
    public Task RemindAsync(MatchDto match, IReadOnlyDictionary<Guid, MemberInfoDto> members, bool isToday) =>
        NotifyAsync(nameof(RemindAsync), () => match.Callups
            .Where(c => c.Response != CallupResponse.Declined)
            .Select(c => ForCallup(match, c.MemberId, members, NotificationType.MatchReminder,
                (self, name) => self
                    ? $"{(isToday ? "Hoy" : "Mañana")}: {Versus(match)}"
                    : $"{(isToday ? "Hoy" : "Mañana")} juega {name}: {Versus(match)}",
                $"{match.SportName} · {Place(match)} · {When(match.StartsAt)}{Meet(match)}{Location(match)}." +
                (c.Response == CallupResponse.Pending ? " Falta confirmar la asistencia." : string.Empty))),
            actorUserId: Guid.Empty);

    // --- Entrenamientos (a los jugadores activos de la categoría, o a sus titulares; enlace al inicio) ------------

    public Task TrainingScheduledAsync(TrainingSlotDto slot, IEnumerable<MemberInfoDto> players, bool isNew, Guid actorUserId) =>
        ToPlayersAsync(nameof(TrainingScheduledAsync), players, NotificationType.TrainingScheduled,
            isNew ? $"Nuevo horario de entrenamiento: {slot.CategoryName}" : $"Cambió el horario de entrenamiento: {slot.CategoryName}",
            $"{slot.SportName} · los {Days[(int)slot.DayOfWeek]} {Hours(slot)}{Location(slot.Location)}.", actorUserId);

    public Task TrainingRemovedAsync(TrainingSlotDto slot, IEnumerable<MemberInfoDto> players, Guid actorUserId) =>
        ToPlayersAsync(nameof(TrainingRemovedAsync), players, NotificationType.TrainingScheduled,
            $"Se quitó un horario de entrenamiento: {slot.CategoryName}",
            $"{slot.SportName} · ya no se entrena los {Days[(int)slot.DayOfWeek]} {Hours(slot)}.", actorUserId);

    public Task TrainingCancelledAsync(TrainingSlotDto slot, DateOnly date, string? reason, IEnumerable<MemberInfoDto> players, Guid actorUserId) =>
        ToPlayersAsync(nameof(TrainingCancelledAsync), players, NotificationType.TrainingCancelled,
            $"Se suspende el entrenamiento: {slot.CategoryName}",
            $"{slot.SportName} · {Day(date)} {Hours(slot)}.{(string.IsNullOrWhiteSpace(reason) ? string.Empty : $" Motivo: {reason.Trim()}")}",
            actorUserId);

    public Task TrainingRestoredAsync(TrainingSlotDto slot, DateOnly date, IEnumerable<MemberInfoDto> players, Guid actorUserId) =>
        ToPlayersAsync(nameof(TrainingRestoredAsync), players, NotificationType.TrainingRestored,
            $"Se vuelve a entrenar: {slot.CategoryName}",
            $"{slot.SportName} · {Day(date)} {Hours(slot)}, como siempre.", actorUserId);

    // --- Eventos del deporte (a los invitados, o a sus titulares; uno por destinatario) -------------------------

    public Task SportEventCreatedAsync(SportEventDto sportEvent, IEnumerable<MemberInfoDto> invited, Guid actorUserId) =>
        ToEventInviteesAsync(nameof(SportEventCreatedAsync), sportEvent, invited, NotificationType.SportEventCreated,
            $"Nuevo evento de {sportEvent.SportName}: {sportEvent.Title}",
            $"{EventAudience(sportEvent)} · {EventWhen(sportEvent)}{Location(sportEvent.Location)}. Confirma si vas.", actorUserId);

    public Task SportEventChangedAsync(SportEventDto sportEvent, IEnumerable<MemberInfoDto> invited, Guid actorUserId) =>
        ToEventInviteesAsync(nameof(SportEventChangedAsync), sportEvent, invited, NotificationType.SportEventChanged,
            $"Cambió el evento: {sportEvent.Title}",
            $"{sportEvent.SportName} · ahora es el {EventWhen(sportEvent)}{Location(sportEvent.Location)}.", actorUserId);

    public Task SportEventCancelledAsync(SportEventDto sportEvent, IEnumerable<MemberInfoDto> invited, Guid actorUserId) =>
        ToEventInviteesAsync(nameof(SportEventCancelledAsync), sportEvent, invited, NotificationType.SportEventCancelled,
            $"Se suspendió el evento: {sportEvent.Title}",
            $"{sportEvent.SportName} · era el {When(sportEvent.StartsAt)}.", actorUserId);

    private Task ToEventInviteesAsync(
        string operation, SportEventDto sportEvent, IEnumerable<MemberInfoDto> invited, NotificationType type, string title, string body,
        Guid actorUserId) =>
        NotifyAsync(operation, () => invited
            .Select(m => m.UserId ?? m.HolderUserId)
            .OfType<Guid>()
            .Select(userId => new NewNotification(
                userId, type, Trim(title, NotificationLimits.TitleMaxLength), Trim(body, NotificationLimits.BodyMaxLength),
                $"/events/{sportEvent.Id}", EmailTypes.Contains(type))),
            actorUserId);

    /// <summary>"Hockey" o "Hockey (Sub 14, Primera)".</summary>
    private static string EventAudience(SportEventDto sportEvent) =>
        sportEvent.Categories.Count == 0
            ? sportEvent.SportName
            : $"{sportEvent.SportName} ({string.Join(", ", sportEvent.Categories.Select(c => c.Name))})";

    /// <summary>"sábado 04/10 a las 15:00", con el fin si se indicó ("hasta las 19:00" o "hasta el domingo 05/10 a las 13:00").</summary>
    private string EventWhen(SportEventDto sportEvent)
    {
        if (sportEvent.EndsAt is not { } endsAt)
            return When(sportEvent.StartsAt);
        var start = clock.ToClubTime(sportEvent.StartsAt);
        var end = clock.ToClubTime(endsAt);
        return start.Date == end.Date
            ? $"{When(sportEvent.StartsAt)} hasta las {end:HH:mm}"
            : $"{When(sportEvent.StartsAt)} hasta el {When(endsAt)}";
    }

    /// <summary>Un aviso por destinatario (un titular con dos hijos en la categoría recibe uno).</summary>
    private Task ToPlayersAsync(
        string operation, IEnumerable<MemberInfoDto> players, NotificationType type, string title, string body, Guid actorUserId) =>
        NotifyAsync(operation, () => players
            .Select(p => p.UserId ?? p.HolderUserId)
            .OfType<Guid>()
            .Select(userId => new NewNotification(
                userId, type, Trim(title, NotificationLimits.TitleMaxLength), Trim(body, NotificationLimits.BodyMaxLength), "/",
                EmailTypes.Contains(type))),
            actorUserId);

    /// <summary>"de 18:00 a 19:30".</summary>
    private static string Hours(TrainingSlotDto slot) => $"de {slot.StartTime:HH\\:mm} a {slot.EndTime:HH\\:mm}";

    /// <summary>"martes 06/10".</summary>
    private static string Day(DateOnly date) => $"{Days[(int)date.DayOfWeek]} {date:dd/MM}";

    private static string Location(string? location) => location is null ? string.Empty : $" en {location}";

    /// <summary>"sábado 04/10 a las 15:00", en la hora del club.</summary>
    public string When(DateTime utc)
    {
        var local = clock.ToClubTime(utc);
        return $"{Days[(int)local.DayOfWeek]} {local:dd/MM} a las {local:HH:mm}";
    }

    private async Task NotifyAsync(string operation, Func<IEnumerable<NewNotification?>> build, Guid actorUserId)
    {
        try
        {
            var notifications = build()
                .OfType<NewNotification>()
                .Where(n => n.UserId != actorUserId)
                // Un titular con dos hijos citados recibe dos avisos (uno por cada uno), pero no el mismo dos veces
                .DistinctBy(n => (n.UserId, n.Title))
                .ToList();
            // La operación ya se guardó: aunque el cliente se desconecte, los avisos se guardan igual
            await publisher.PublishAsync(notifications, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogNotificationsFailed(operation, ex);
        }
    }

    /// <summary>Al citado si tiene cuenta; si no, a su titular (el título dice de quién se trata).</summary>
    private static NewNotification? ForCallup(
        MatchDto match, Guid memberId, IReadOnlyDictionary<Guid, MemberInfoDto> members, NotificationType type,
        Func<bool, string, string> title, string body)
    {
        if (!members.TryGetValue(memberId, out var member))
            return null;
        var recipient = member.UserId ?? member.HolderUserId;
        if (recipient is null)
            return null;

        var callup = match.Callups.FirstOrDefault(c => c.MemberId == memberId);
        var name = callup is null ? $"{member.FirstName} {member.LastName}".Trim() : $"{callup.FirstName} {callup.LastName}".Trim();
        return new NewNotification(
            recipient.Value,
            type,
            Trim(title(member.UserId is not null, name), NotificationLimits.TitleMaxLength),
            Trim(body, NotificationLimits.BodyMaxLength),
            $"/matches/{match.Id}",
            EmailTypes.Contains(type));
    }

    private static string Versus(MatchDto match) => $"{match.CategoryName} vs {match.Opponent}";

    private static string Place(MatchDto match) => match.IsHome ? "de local" : "de visitante";

    private string Meet(MatchDto match) =>
        match.MeetAt is { } meetAt ? $", presentación a las {clock.ToClubTime(meetAt):HH:mm}" : string.Empty;

    private static string Location(MatchDto match) => Location(match.Location);

    private static string Trim(string text, int maxLength) =>
        text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 1), "…");
}
