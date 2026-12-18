using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Exceptions;
using ParqueSur.Shared.Text;

namespace ParqueSur.Schedule.Domain.Entities;

/// <summary>
/// Evento de un deporte (torneo, encuentro, evento social, viaje…), dirigido a todo el deporte o a algunas de sus
/// categorías (de Sports: aquí solo sus Ids), con la respuesta opcional "voy / no voy" de cada socio. Es el agregado
/// raíz: categorías y respuestas solo cambian a través de él. Mientras no empieza se puede editar y contestar; se
/// suspende (no se borra).
/// </summary>
internal class SportEvent
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SportId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime? EndsAt { get; private set; }
    public string? Location { get; private set; }
    public SportEventStatus Status { get; private set; } = SportEventStatus.Scheduled;
    public DateTime? CancelledAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<SportEventCategory> categories = [];
    /// <summary>Las categorías a las que va dirigido; ninguna = todo el deporte.</summary>
    public IReadOnlyCollection<SportEventCategory> Categories => categories;

    private readonly List<SportEventResponse> responses = [];
    public IReadOnlyCollection<SportEventResponse> Responses => responses;

    private SportEvent() { }

    internal static SportEvent Create(
        Guid sportId,
        IEnumerable<Guid> categoryIds,
        string title,
        string? description,
        DateTime startsAt,
        DateTime? endsAt,
        string? location,
        Guid createdByUserId,
        DateTime now)
    {
        var sportEvent = new SportEvent { SportId = sportId, CreatedByUserId = createdByUserId };
        sportEvent.SetDetails(title, description, startsAt, endsAt, location, now);
        sportEvent.SetCategories(categoryIds);
        return sportEvent;
    }

    public bool HasStartedBy(DateTime now) => StartsAt <= now;

    /// <summary>Se puede editar y contestar: está programado y todavía no empezó.</summary>
    public bool IsOpenAt(DateTime now) => Status == SportEventStatus.Scheduled && !HasStartedBy(now);

    internal void Update(
        IEnumerable<Guid> categoryIds, string title, string? description, DateTime startsAt, DateTime? endsAt, string? location,
        DateTime now)
    {
        EnsureOpen(now);
        SetDetails(title, description, startsAt, endsAt, location, now);
        SetCategories(categoryIds);
    }

    internal void Cancel(DateTime now)
    {
        EnsureOpen(now);
        Status = SportEventStatus.Cancelled;
        CancelledAt = now;
    }

    /// <summary>Va o no va; se puede cambiar de opinión mientras el evento siga abierto.</summary>
    internal void Respond(Guid memberId, CallupResponse response, Guid respondedByUserId, DateTime now)
    {
        EnsureOpen(now);
        var existing = responses.SingleOrDefault(r => r.MemberId == memberId);
        var target = existing ?? SportEventResponse.Create(Id, memberId);
        target.Respond(response, respondedByUserId, now);
        if (existing is null)
            responses.Add(target);
    }

    /// <summary>Deja exactamente esas categorías (las que ya estaban conservan su fila).</summary>
    private void SetCategories(IEnumerable<Guid> categoryIds)
    {
        var wanted = categoryIds.ToHashSet();
        categories.RemoveAll(c => !wanted.Contains(c.CategoryId));
        foreach (var categoryId in wanted.Where(id => categories.All(c => c.CategoryId != id)))
            categories.Add(SportEventCategory.Create(Id, categoryId));
    }

    private void SetDetails(string title, string? description, DateTime startsAt, DateTime? endsAt, string? location, DateTime now)
    {
        if (startsAt <= now)
            throw new SportEventStartsInPastException(startsAt);
        if (endsAt <= startsAt)
            throw new SportEventEndsBeforeStartException(endsAt.Value);

        Title = ValidateTitle(title);
        Description = Match.Optional(description, SportEventConstants.DescriptionMaxLength, v => new SportEventDescriptionMaxLengthException(v));
        StartsAt = startsAt;
        EndsAt = endsAt;
        Location = Match.Optional(location, SportEventConstants.LocationMaxLength, v => new SportEventLocationMaxLengthException(v));
    }

    private void EnsureOpen(DateTime now)
    {
        if (Status == SportEventStatus.Cancelled)
            throw new SportEventCancelledException(Id);
        if (HasStartedBy(now))
            throw new SportEventAlreadyStartedException(Id);
    }

    private static string ValidateTitle(string title)
    {
        title = TextRules.Label(title);
        if (title.Length == 0)
            throw new SportEventTitleNullOrEmptyException(title);
        if (title.Length < SportEventConstants.TitleMinLength)
            throw new SportEventTitleMinLengthException(title);
        if (title.Length > SportEventConstants.TitleMaxLength)
            throw new SportEventTitleMaxLengthException(title);
        return title;
    }
}
