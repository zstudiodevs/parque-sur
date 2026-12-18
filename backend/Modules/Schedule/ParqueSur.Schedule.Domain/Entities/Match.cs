using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Exceptions;
using ParqueSur.Shared.Text;

namespace ParqueSur.Schedule.Domain.Entities;

/// <summary>
/// Partido de una categoría (de Sports: aquí solo sus Ids) contra un rival, con la citación de sus jugadores (miembros de
/// Members). Es el agregado raíz: las citaciones solo cambian a través de él. Mientras no empieza se puede editar, citar
/// y contestar; se suspende (no se borra) para que quede el historial.
/// </summary>
internal class Match
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SportId { get; private set; }
    public Guid CategoryId { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime? MeetAt { get; private set; }
    public string Opponent { get; private set; } = string.Empty;
    public bool IsHome { get; private set; }
    public string? Location { get; private set; }
    public string? Notes { get; private set; }
    public MatchStatus Status { get; private set; } = MatchStatus.Scheduled;
    public DateTime? CancelledAt { get; private set; }
    /// <summary>Cuándo se mandó el recordatorio a los citados (una sola vez por partido).</summary>
    public DateTime? ReminderSentAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<MatchCallup> callups = [];
    public IReadOnlyCollection<MatchCallup> Callups => callups;

    private Match() { }

    internal static Match Create(
        Guid sportId,
        Guid categoryId,
        DateTime startsAt,
        DateTime? meetAt,
        string opponent,
        bool isHome,
        string? location,
        string? notes,
        IEnumerable<Guid> calledMemberIds,
        Guid createdByUserId,
        DateTime now)
    {
        var match = new Match
        {
            SportId = sportId,
            CategoryId = categoryId,
            CreatedByUserId = createdByUserId,
        };
        match.SetDetails(startsAt, meetAt, opponent, isHome, location, notes, now);
        match.AddCallups(calledMemberIds);
        return match;
    }

    public bool HasStartedBy(DateTime now) => StartsAt <= now;

    /// <summary>Se puede editar, citar y contestar: está programado y todavía no empezó.</summary>
    public bool IsOpenAt(DateTime now) => Status == MatchStatus.Scheduled && !HasStartedBy(now);

    internal void Update(DateTime startsAt, DateTime? meetAt, string opponent, bool isHome, string? location, string? notes, DateTime now)
    {
        EnsureOpen(now);
        SetDetails(startsAt, meetAt, opponent, isHome, location, notes, now);
    }

    /// <summary>Deja citados exactamente a esos miembros: los que ya estaban conservan su respuesta.</summary>
    internal void SetCallups(IEnumerable<Guid> memberIds, DateTime now)
    {
        EnsureOpen(now);
        var wanted = memberIds.ToHashSet();
        callups.RemoveAll(c => !wanted.Contains(c.MemberId));
        AddCallups(wanted);
    }

    internal void Cancel(DateTime now)
    {
        EnsureOpen(now);
        Status = MatchStatus.Cancelled;
        CancelledAt = now;
    }

    /// <summary>Registra que se mandó el recordatorio (idempotente: conserva el primero).</summary>
    internal void MarkReminded(DateTime now) => ReminderSentAt ??= now;

    internal void Respond(Guid memberId, CallupResponse response, string? note, Guid respondedByUserId, DateTime now)
    {
        EnsureOpen(now);
        var callup = callups.SingleOrDefault(c => c.MemberId == memberId) ?? throw new MemberNotCalledException(memberId);
        callup.Respond(response, note, respondedByUserId, now);
    }

    private void AddCallups(IEnumerable<Guid> memberIds)
    {
        foreach (var memberId in memberIds.Distinct())
        {
            if (callups.All(c => c.MemberId != memberId))
                callups.Add(MatchCallup.Create(Id, memberId));
        }
    }

    private void SetDetails(DateTime startsAt, DateTime? meetAt, string opponent, bool isHome, string? location, string? notes, DateTime now)
    {
        if (startsAt <= now)
            throw new MatchStartsInPastException(startsAt);
        if (meetAt > startsAt)
            throw new MatchMeetAfterStartException(meetAt.Value);

        StartsAt = startsAt;
        MeetAt = meetAt;
        Opponent = ValidateOpponent(opponent);
        IsHome = isHome;
        Location = Optional(location, MatchConstants.LocationMaxLength, v => new MatchLocationMaxLengthException(v));
        Notes = Optional(notes, MatchConstants.NotesMaxLength, v => new MatchNotesMaxLengthException(v));
    }

    private void EnsureOpen(DateTime now)
    {
        if (Status == MatchStatus.Cancelled)
            throw new MatchCancelledException(Id);
        if (HasStartedBy(now))
            throw new MatchAlreadyStartedException(Id);
    }

    private static string ValidateOpponent(string opponent)
    {
        opponent = TextRules.Label(opponent);
        if (opponent.Length == 0)
            throw new MatchOpponentNullOrEmptyException(opponent);
        if (opponent.Length < MatchConstants.OpponentMinLength)
            throw new MatchOpponentMinLengthException(opponent);
        if (opponent.Length > MatchConstants.OpponentMaxLength)
            throw new MatchOpponentMaxLengthException(opponent);
        return opponent;
    }

    /// <summary>Texto libre opcional (<see cref="TextRules.FreeText"/>): vacío = null; con largo máximo.</summary>
    internal static string? Optional(string? value, int maxLength, Func<string, Exception> tooLong)
    {
        var text = TextRules.FreeText(value);
        if (text.Length > maxLength)
            throw tooLong(text);
        return text.Length == 0 ? null : text;
    }
}
