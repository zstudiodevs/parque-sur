using Microsoft.Extensions.Logging;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Schedule.Application.Exceptions;
using ParqueSur.Schedule.Application.Extensions;
using ParqueSur.Schedule.Application.Notifications;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Schedule.Application.Services;

/// <summary>
/// Casos de uso de los eventos de los deportes. Los gestionan los Admin y la subcomisión del deporte (Members); van
/// dirigidos a los jugadores con inscripción activa del deporte o de las categorías elegidas, calculados al leer (quien
/// se inscribe después también queda invitado). Responder es opcional: sin respuesta cuenta como que no va.
/// </summary>
internal class SportEventsService(
    ILogger<SportEventsService> logger,
    ISportEventsRepository repository,
    IMembersDirectory membersDirectory,
    IUserDirectory userDirectory,
    ISportsCatalog sportsCatalog,
    ScheduleNotifier notifier,
    ClubClock clock) : ISportEventsService
{
    public Task<OperationResult<IReadOnlyList<SportEventDto>>> GetMyUpcomingAsync(Guid userId, bool isAdmin, CancellationToken cancellationToken) =>
        Run(nameof(GetMyUpcomingAsync), userId, async () =>
        {
            var managed = await membersDirectory.GetManagedMemberIds(userId, cancellationToken);
            var committee = await membersDirectory.GetCurrentCommitteeSportIds(userId, cancellationToken);
            var playing = await membersDirectory.GetActiveCategories(managed, cancellationToken);
            var categories = await sportsCatalog.GetCategories(playing.Select(p => p.CategoryId).Distinct(), cancellationToken);
            // Todo el día de hoy (en el club), aunque el evento ya haya empezado
            var events = await repository.GetUpcoming(
                committee, [.. categories.Select(c => (c.SportId, c.Id))], clock.StartOfDayUtc(clock.Today), cancellationToken);
            var context = await Context(managed, cancellationToken);
            return await context.ToDtos(events, e => isAdmin || committee.Contains(e.SportId));
        });

    public Task<OperationResult<IReadOnlyList<SportEventDto>>> GetBySportAsync(
        Guid userId, bool isAdmin, Guid sportId, bool includePast, CancellationToken cancellationToken) =>
        Run(nameof(GetBySportAsync), sportId, async () =>
        {
            await RequireManager(userId, isAdmin, sportId, cancellationToken);
            var events = await repository.GetBySport(sportId, includePast ? null : clock.StartOfDayUtc(clock.Today), cancellationToken);
            var context = await Context(await membersDirectory.GetManagedMemberIds(userId, cancellationToken), cancellationToken);
            return await context.ToDtos(events, _ => true);
        });

    public Task<OperationResult<SportEventDto>> GetAsync(Guid userId, bool isAdmin, Guid eventId, CancellationToken cancellationToken) =>
        Run(nameof(GetAsync), eventId, async () =>
        {
            var sportEvent = await repository.Get(eventId, cancellationToken);
            var context = await Context(await membersDirectory.GetManagedMemberIds(userId, cancellationToken), cancellationToken);
            var canManage = await CanManage(userId, isAdmin, sportEvent.SportId, cancellationToken);
            if (!canManage && !(await context.Invited(sportEvent)).Any(i => context.Managed.Contains(i.MemberId)))
                throw new SportEventAccessDeniedException(eventId);

            return await context.ToDto(sportEvent, canManage);
        });

    public Task<OperationResult<SportEventDto>> CreateAsync(
        Guid userId, bool isAdmin, CreateSportEventRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CreateAsync), request.SportId, async () =>
        {
            await RequireManager(userId, isAdmin, request.SportId, cancellationToken);
            var context = await Context(await membersDirectory.GetManagedMemberIds(userId, cancellationToken), cancellationToken);
            var details = Details(context, request.SportId, request.CategoryIds, request.Title, request.Description,
                request.StartsAt, request.EndsAt, request.Location);

            var created = await repository.Create(request.SportId, details, userId, cancellationToken);

            var dto = await context.ToDto(created, canManage: true);
            await notifier.SportEventCreatedAsync(dto, await context.InvitedMembers(created), userId);
            return dto;
        });

    public Task<OperationResult<SportEventDto>> UpdateAsync(
        Guid userId, bool isAdmin, Guid eventId, UpdateSportEventRequest request, CancellationToken cancellationToken) =>
        Run(nameof(UpdateAsync), eventId, async () =>
        {
            var before = await repository.Get(eventId, cancellationToken);
            await RequireManager(userId, isAdmin, before.SportId, cancellationToken);
            var context = await Context(await membersDirectory.GetManagedMemberIds(userId, cancellationToken), cancellationToken);
            var details = Details(context, before.SportId, request.CategoryIds, request.Title, request.Description,
                request.StartsAt, request.EndsAt, request.Location);
            var invitedBefore = (await context.Invited(before)).Select(i => i.MemberId).ToHashSet();

            var updated = await repository.Update(eventId, details, cancellationToken);

            var dto = await context.ToDto(updated, canManage: true);
            var invited = await context.InvitedMembers(updated);
            // A los nuevos invitados (categorías agregadas) se les avisa el evento; a los demás, solo lo que cambia la cita
            await notifier.SportEventCreatedAsync(dto, invited.Where(m => !invitedBefore.Contains(m.MemberId)), userId);
            if (before.Title != updated.Title || before.StartsAt != updated.StartsAt || before.EndsAt != updated.EndsAt
                || before.Location != updated.Location)
                await notifier.SportEventChangedAsync(dto, invited.Where(m => invitedBefore.Contains(m.MemberId)), userId);
            return dto;
        });

    public Task<OperationResult<SportEventDto>> CancelAsync(Guid userId, bool isAdmin, Guid eventId, CancellationToken cancellationToken) =>
        Run(nameof(CancelAsync), eventId, async () =>
        {
            var before = await repository.Get(eventId, cancellationToken);
            await RequireManager(userId, isAdmin, before.SportId, cancellationToken);

            var cancelled = await repository.Cancel(eventId, cancellationToken);

            var context = await Context(await membersDirectory.GetManagedMemberIds(userId, cancellationToken), cancellationToken);
            var dto = await context.ToDto(cancelled, canManage: true);
            await notifier.SportEventCancelledAsync(dto, await context.InvitedMembers(cancelled), userId);
            return dto;
        });

    public Task<OperationResult<SportEventDto>> RespondAsync(
        Guid userId, bool isAdmin, Guid eventId, Guid memberId, RespondSportEventRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RespondAsync), eventId, async () =>
        {
            var context = await Context(await membersDirectory.GetManagedMemberIds(userId, cancellationToken), cancellationToken);
            if (!context.Managed.Contains(memberId))
                throw new CannotRespondSportEventException(memberId);
            var sportEvent = await repository.Get(eventId, cancellationToken);
            if ((await context.Invited(sportEvent)).All(i => i.MemberId != memberId))
                throw new SportEventMemberNotInvitedException(memberId);

            var updated = await repository.Respond(eventId, memberId, request.Response, userId, cancellationToken);
            return await context.ToDto(updated, await CanManage(userId, isAdmin, updated.SportId, cancellationToken));
        });

    // --- Ayudas ------------------------------------------------------------------------------------

    private async Task<bool> CanManage(Guid userId, bool isAdmin, Guid sportId, CancellationToken cancellationToken) =>
        isAdmin || (await membersDirectory.GetCurrentCommitteeSportIds(userId, cancellationToken)).Contains(sportId);

    private async Task RequireManager(Guid userId, bool isAdmin, Guid sportId, CancellationToken cancellationToken)
    {
        if (!await CanManage(userId, isAdmin, sportId, cancellationToken))
            throw new NotEventManagerException(sportId);
    }

    /// <summary>Valida el deporte y las categorías elegidas (activos) y arma los datos a guardar.</summary>
    private static SportEventDetails Details(
        SportEventsContext context, Guid sportId, IReadOnlyList<Guid>? categoryIds, string title, string? description,
        DateTime startsAt, DateTime? endsAt, string? location)
    {
        var sport = context.Sports.GetValueOrDefault(sportId) ?? throw new SportEventSportNotFoundException(sportId);
        if (!sport.IsActive)
            throw new SportEventSportNotAvailableException(sportId);
        var categories = (categoryIds ?? []).Distinct().ToList();
        var invalid = categories.FirstOrDefault(id => !sport.Categories.Any(c => c.Id == id && c.IsActive));
        if (invalid != Guid.Empty)
            throw new SportEventCategoryNotAvailableException(invalid);

        return new SportEventDetails(
            categories, title ?? string.Empty, description, ToUtc(startsAt), endsAt is { } end ? ToUtc(end) : null, location);
    }

    /// <summary>El frontend manda los instantes en UTC; sin zona, se toman como UTC.</summary>
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };

    private async Task<SportEventsContext> Context(IReadOnlyCollection<Guid> managed, CancellationToken cancellationToken) =>
        new((await sportsCatalog.GetAllSports(cancellationToken)).ToDictionary(s => s.Id), managed.ToHashSet(),
            membersDirectory, userDirectory, clock.UtcNow, cancellationToken);

    /// <summary>Ejecuta la operación y traduce las excepciones de dominio/persistencia a un resultado fallido.</summary>
    private async Task<OperationResult<T>> Run<T>(string operation, Guid? target, Func<Task<T>> action)
    {
        try
        {
            return OperationResult<T>.Success(await action());
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMatchesOperationFailed(operation, target, ex);
            return OperationResult<T>.Failure(ex);
        }
    }
}

/// <summary>
/// Los datos de otros módulos para armar los eventos de una operación: el catálogo deportivo, los jugadores de cada
/// categoría (se piden una vez por categoría) y los nombres de los invitados.
/// </summary>
internal sealed class SportEventsContext(
    IReadOnlyDictionary<Guid, SportCatalogDto> sports,
    IReadOnlySet<Guid> managed,
    IMembersDirectory membersDirectory,
    IUserDirectory userDirectory,
    DateTime now,
    CancellationToken cancellationToken)
{
    private readonly Dictionary<Guid, IReadOnlyList<Guid>> players = [];

    public IReadOnlyDictionary<Guid, SportCatalogDto> Sports => sports;

    /// <summary>Miembros por los que responde el usuario.</summary>
    public IReadOnlySet<Guid> Managed => managed;

    /// <summary>Los invitados (jugadores activos de las categorías del evento o de todo el deporte) con su categoría.</summary>
    public async Task<IReadOnlyList<(Guid MemberId, Guid CategoryId)>> Invited(SportEventDataDto sportEvent)
    {
        IEnumerable<Guid> categoryIds = sportEvent.CategoryIds.Count > 0
            ? sportEvent.CategoryIds
            : sports.GetValueOrDefault(sportEvent.SportId)?.Categories.Select(c => c.Id) ?? [];
        var result = new List<(Guid, Guid)>();
        foreach (var categoryId in categoryIds)
        {
            if (!players.TryGetValue(categoryId, out var memberIds))
                players[categoryId] = memberIds = await membersDirectory.GetActivePlayerMemberIds(categoryId, cancellationToken);
            result.AddRange(memberIds.Select(m => (m, categoryId)));
        }
        // Una inscripción viva por socio y deporte: no se repiten, pero por las dudas
        return [.. result.DistinctBy(r => r.Item1)];
    }

    /// <summary>Los invitados con su cuenta y su titular, para avisarles.</summary>
    public async Task<IReadOnlyList<MemberInfoDto>> InvitedMembers(SportEventDataDto sportEvent) =>
        await membersDirectory.GetMembers((await Invited(sportEvent)).Select(i => i.MemberId), cancellationToken);

    public async Task<IReadOnlyList<SportEventDto>> ToDtos(IEnumerable<SportEventDataDto> events, Func<SportEventDataDto, bool> canManage)
    {
        var result = new List<SportEventDto>();
        foreach (var sportEvent in events)
            result.Add(await ToDto(sportEvent, canManage(sportEvent)));
        return result;
    }

    public async Task<SportEventDto> ToDto(SportEventDataDto sportEvent, bool canManage)
    {
        var sport = sports.GetValueOrDefault(sportEvent.SportId);
        var categoryNames = sport?.Categories.ToDictionary(c => c.Id, c => c.Name) ?? [];
        var invited = await Invited(sportEvent);
        var responses = sportEvent.Responses.ToDictionary(r => r.MemberId);
        var open = sportEvent.Status == SportEventStatus.Scheduled && sportEvent.StartsAt > now;

        // Quien gestiona ve a todos; los demás, solo a los suyos
        var visible = invited.Where(i => canManage || managed.Contains(i.MemberId)).ToList();
        var members = (await membersDirectory.GetMembers(visible.Select(v => v.MemberId), cancellationToken)).ToDictionary(m => m.MemberId);
        var users = (await userDirectory.GetByIds(members.Values.Where(m => m.UserId is not null).Select(m => m.UserId!.Value), cancellationToken))
            .ToDictionary(u => u.Id);
        var attendees = visible
            .Select(v =>
            {
                var member = members.GetValueOrDefault(v.MemberId);
                var user = member?.UserId is { } id ? users.GetValueOrDefault(id) : null;
                var response = responses.GetValueOrDefault(v.MemberId);
                var isMine = managed.Contains(v.MemberId);
                return new SportEventAttendeeDto(
                    v.MemberId,
                    user?.FirstName ?? member?.FirstName ?? string.Empty,
                    user?.LastName ?? member?.LastName ?? string.Empty,
                    categoryNames.GetValueOrDefault(v.CategoryId) ?? string.Empty,
                    response?.Response ?? CallupResponse.Pending,
                    response?.RespondedAt,
                    isMine,
                    open && isMine);
            })
            .OrderBy(a => a.LastName)
            .ThenBy(a => a.FirstName)
            .ToList();

        var going = invited.Count(i => responses.GetValueOrDefault(i.MemberId)?.Response == CallupResponse.Confirmed);
        var noResponse = invited.Count(i => !responses.ContainsKey(i.MemberId));
        return new SportEventDto(
            sportEvent.Id,
            sportEvent.SportId,
            sport?.Name ?? string.Empty,
            [.. sportEvent.CategoryIds.Select(id => new SportEventCategoryDto(id, categoryNames.GetValueOrDefault(id) ?? string.Empty))],
            sportEvent.Title,
            sportEvent.Description,
            sportEvent.StartsAt,
            sportEvent.EndsAt,
            sportEvent.Location,
            sportEvent.Status,
            sportEvent.CancelledAt,
            canManage,
            invited.Count,
            going,
            invited.Count - going,
            noResponse,
            attendees);
    }
}
