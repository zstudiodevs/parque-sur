using Microsoft.Extensions.Logging;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Schedule.Application.Extensions;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Shared.Time;

namespace ParqueSur.Schedule.Application.Notifications;

/// <summary>
/// Avisos de los partidos (en español, como los ve el socio): citación, baja de la citación, cambios y suspensión. A cada
/// citado lo representa su cuenta o, si es un menor sin cuenta, el titular de su grupo. Se publican cuando la operación
/// ya se guardó: no se avisa a quien hizo la acción y un fallo solo se registra.
/// </summary>
internal class ScheduleNotifier(ILogger<ScheduleNotifier> logger, INotificationPublisher publisher, ClubClock clock)
{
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
            $"/matches/{match.Id}");
    }

    private static string Versus(MatchDto match) => $"{match.CategoryName} vs {match.Opponent}";

    private static string Place(MatchDto match) => match.IsHome ? "de local" : "de visitante";

    private string Meet(MatchDto match) =>
        match.MeetAt is { } meetAt ? $", presentación a las {clock.ToClubTime(meetAt):HH:mm}" : string.Empty;

    private static string Location(MatchDto match) => match.Location is { } location ? $" en {location}" : string.Empty;

    private static string Trim(string text, int maxLength) =>
        text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 1), "…");
}
