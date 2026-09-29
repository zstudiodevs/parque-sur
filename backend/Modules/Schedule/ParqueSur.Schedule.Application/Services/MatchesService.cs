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
/// Casos de uso de los partidos. Quién es entrenador, quién juega en la categoría y quién responde por quién lo sabe
/// Members (<see cref="IMembersDirectory"/>); los nombres vienen de Users y de Members, y el deporte y la categoría, de
/// Sports.
/// </summary>
internal class MatchesService(
    ILogger<MatchesService> logger,
    IMatchesRepository matchesRepository,
    IMembersDirectory membersDirectory,
    IUserDirectory userDirectory,
    ISportsCatalog sportsCatalog,
    ScheduleNotifier notifier,
    ClubClock clock) : IMatchesService
{
    public Task<OperationResult<IReadOnlyList<MatchDto>>> GetMyUpcomingAsync(Guid userId, bool isAdmin, CancellationToken cancellationToken) =>
        Run(nameof(GetMyUpcomingAsync), userId, async () =>
        {
            var managed = await membersDirectory.GetManagedMemberIds(userId, cancellationToken);
            var coached = await membersDirectory.GetCurrentCoachCategoryIds(userId, cancellationToken);
            // Todo el día de hoy (en el club), aunque el partido ya haya empezado
            var matches = await matchesRepository.GetUpcoming(managed, coached, clock.StartOfDayUtc(clock.Today), cancellationToken);
            var context = await Context(matches, managed, cancellationToken);
            return (IReadOnlyList<MatchDto>)[.. matches.Select(m => ToDto(m, isAdmin || coached.Contains(m.CategoryId), context))];
        });

    public Task<OperationResult<MatchDto>> GetAsync(Guid userId, bool isAdmin, Guid matchId, CancellationToken cancellationToken) =>
        Run(nameof(GetAsync), matchId, async () =>
        {
            var match = await matchesRepository.Get(matchId, cancellationToken);
            var managed = await membersDirectory.GetManagedMemberIds(userId, cancellationToken);
            var canManage = await CanManage(userId, isAdmin, match.CategoryId, cancellationToken);
            if (!canManage && !match.Callups.Any(c => managed.Contains(c.MemberId)))
                throw new MatchAccessDeniedException(matchId);

            return ToDto(match, canManage, await Context([match], managed, cancellationToken));
        });

    public Task<OperationResult<IReadOnlyList<MatchDto>>> GetByCategoryAsync(
        Guid userId, bool isAdmin, Guid categoryId, bool includePast, CancellationToken cancellationToken) =>
        Run(nameof(GetByCategoryAsync), categoryId, async () =>
        {
            await RequireManager(userId, isAdmin, categoryId, cancellationToken);
            var matches = await matchesRepository.GetByCategory(
                categoryId, includePast ? null : clock.StartOfDayUtc(clock.Today), cancellationToken);
            var managed = await membersDirectory.GetManagedMemberIds(userId, cancellationToken);
            var context = await Context(matches, managed, cancellationToken);
            return (IReadOnlyList<MatchDto>)[.. matches.Select(m => ToDto(m, true, context))];
        });

    public Task<OperationResult<MatchDto>> CreateAsync(Guid userId, bool isAdmin, CreateMatchRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CreateAsync), request.CategoryId, async () =>
        {
            await RequireManager(userId, isAdmin, request.CategoryId, cancellationToken);
            var category = (await sportsCatalog.GetCategories([request.CategoryId], cancellationToken)).SingleOrDefault()
                ?? throw new MatchCategoryNotFoundException(request.CategoryId);
            if (!category.IsAvailable)
                throw new MatchCategoryNotAvailableException(category.Id);
            var called = (request.CalledMemberIds ?? []).Distinct().ToList();
            await EnsurePlayers(request.CategoryId, called, cancellationToken);

            var created = await matchesRepository.Create(
                category.SportId,
                category.Id,
                Details(request.StartsAt, request.MeetAt, request.Opponent, request.IsHome, request.Location, request.Notes),
                called,
                userId,
                cancellationToken);

            var (dto, members) = await Enriched(created, userId, canManage: true, cancellationToken);
            await notifier.CalledAsync(dto, called, members, userId);
            return dto;
        });

    public Task<OperationResult<MatchDto>> UpdateAsync(
        Guid userId, bool isAdmin, Guid matchId, UpdateMatchRequest request, CancellationToken cancellationToken) =>
        Run(nameof(UpdateAsync), matchId, async () =>
        {
            var before = await matchesRepository.Get(matchId, cancellationToken);
            await RequireManager(userId, isAdmin, before.CategoryId, cancellationToken);

            var updated = await matchesRepository.Update(
                matchId,
                Details(request.StartsAt, request.MeetAt, request.Opponent, request.IsHome, request.Location, request.Notes),
                cancellationToken);

            var (dto, members) = await Enriched(updated, userId, canManage: true, cancellationToken);
            // Solo se avisa lo que cambia la logística de los citados (no una corrección de las notas)
            if (before.StartsAt != updated.StartsAt || before.MeetAt != updated.MeetAt || before.IsHome != updated.IsHome
                || before.Location != updated.Location || before.Opponent != updated.Opponent)
                await notifier.ChangedAsync(dto, members, userId);
            return dto;
        });

    public Task<OperationResult<MatchDto>> SetCallupsAsync(
        Guid userId, bool isAdmin, Guid matchId, SetCallupsRequest request, CancellationToken cancellationToken) =>
        Run(nameof(SetCallupsAsync), matchId, async () =>
        {
            var before = await matchesRepository.Get(matchId, cancellationToken);
            await RequireManager(userId, isAdmin, before.CategoryId, cancellationToken);
            var wanted = (request.MemberIds ?? []).Distinct().ToList();
            var previous = before.Callups.Select(c => c.MemberId).ToHashSet();
            var added = wanted.Where(id => !previous.Contains(id)).ToList();
            var removed = previous.Where(id => !wanted.Contains(id)).ToList();
            // Los que ya estaban citados se conservan aunque hayan dejado de jugar en la categoría
            await EnsurePlayers(before.CategoryId, added, cancellationToken);

            var updated = await matchesRepository.SetCallups(matchId, wanted, cancellationToken);

            var (dto, members) = await Enriched(updated, userId, canManage: true, cancellationToken, extraMemberIds: removed);
            await notifier.CalledAsync(dto, added, members, userId);
            await notifier.UncalledAsync(dto, removed, members, userId);
            return dto;
        });

    public Task<OperationResult<MatchDto>> CancelAsync(Guid userId, bool isAdmin, Guid matchId, CancellationToken cancellationToken) =>
        Run(nameof(CancelAsync), matchId, async () =>
        {
            var before = await matchesRepository.Get(matchId, cancellationToken);
            await RequireManager(userId, isAdmin, before.CategoryId, cancellationToken);

            var cancelled = await matchesRepository.Cancel(matchId, cancellationToken);

            var (dto, members) = await Enriched(cancelled, userId, canManage: true, cancellationToken);
            await notifier.CancelledAsync(dto, members, userId);
            return dto;
        });

    public Task<OperationResult<MatchDto>> RespondAsync(
        Guid userId, bool isAdmin, Guid matchId, Guid memberId, RespondCallupRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RespondAsync), matchId, async () =>
        {
            var managed = await membersDirectory.GetManagedMemberIds(userId, cancellationToken);
            if (!managed.Contains(memberId))
                throw new CannotRespondCallupException(memberId);

            var updated = await matchesRepository.Respond(matchId, memberId, request.Response, request.Note, userId, cancellationToken);
            var canManage = await CanManage(userId, isAdmin, updated.CategoryId, cancellationToken);
            return ToDto(updated, canManage, await Context([updated], managed, cancellationToken));
        });

    // --- Ayudas ------------------------------------------------------------------------------------

    private async Task<bool> CanManage(Guid userId, bool isAdmin, Guid categoryId, CancellationToken cancellationToken) =>
        isAdmin || await membersDirectory.GetCurrentCoachRole(userId, categoryId, cancellationToken) is not null;

    private async Task RequireManager(Guid userId, bool isAdmin, Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await CanManage(userId, isAdmin, categoryId, cancellationToken))
            throw new NotMatchManagerException(categoryId);
    }

    private async Task EnsurePlayers(Guid categoryId, IReadOnlyCollection<Guid> memberIds, CancellationToken cancellationToken)
    {
        if (memberIds.Count == 0)
            return;
        var players = (await membersDirectory.GetActivePlayerMemberIds(categoryId, cancellationToken)).ToHashSet();
        var notPlayer = memberIds.FirstOrDefault(id => !players.Contains(id));
        if (notPlayer != Guid.Empty)
            throw new CallupMemberNotPlayerException(notPlayer);
    }

    private static MatchDetails Details(DateTime startsAt, DateTime? meetAt, string opponent, bool isHome, string? location, string? notes) =>
        new(ToUtc(startsAt), meetAt is { } meet ? ToUtc(meet) : null, opponent ?? string.Empty, isHome, location, notes);

    /// <summary>El frontend manda los instantes en UTC; sin zona, se toman como UTC.</summary>
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };

    /// <summary>El partido completo y los miembros citados (para avisarles).</summary>
    private async Task<(MatchDto Match, IReadOnlyDictionary<Guid, MemberInfoDto> Members)> Enriched(
        MatchDataDto match, Guid userId, bool canManage, CancellationToken cancellationToken, IEnumerable<Guid>? extraMemberIds = null)
    {
        var managed = await membersDirectory.GetManagedMemberIds(userId, cancellationToken);
        var context = await Context([match], managed, cancellationToken, extraMemberIds);
        return (ToDto(match, canManage, context), context.Members);
    }

    private sealed record EnrichContext(
        IReadOnlyDictionary<Guid, CategoryInfoDto> Categories,
        IReadOnlyDictionary<Guid, MemberInfoDto> Members,
        IReadOnlyDictionary<Guid, UserSummaryDto> Users,
        IReadOnlySet<Guid> Managed,
        DateTime Now);

    private async Task<EnrichContext> Context(
        IReadOnlyCollection<MatchDataDto> matches, IReadOnlyCollection<Guid> managed, CancellationToken cancellationToken,
        IEnumerable<Guid>? extraMemberIds = null)
    {
        var categories = (await sportsCatalog.GetCategories(matches.Select(m => m.CategoryId).Distinct(), cancellationToken))
            .ToDictionary(c => c.Id);
        var memberIds = matches.SelectMany(m => m.Callups).Select(c => c.MemberId).Concat(extraMemberIds ?? []).Distinct().ToList();
        var members = (await membersDirectory.GetMembers(memberIds, cancellationToken)).ToDictionary(m => m.MemberId);
        var users = (await userDirectory.GetByIds(members.Values.Where(m => m.UserId is not null).Select(m => m.UserId!.Value), cancellationToken))
            .ToDictionary(u => u.Id);
        return new EnrichContext(categories, members, users, managed.ToHashSet(), clock.UtcNow);
    }

    private static MatchDto ToDto(MatchDataDto match, bool canManage, EnrichContext context)
    {
        var category = context.Categories.GetValueOrDefault(match.CategoryId);
        var open = match.Status == MatchStatus.Scheduled && match.StartsAt > context.Now;
        var callups = match.Callups
            .Select(c =>
            {
                var member = context.Members.GetValueOrDefault(c.MemberId);
                var user = member?.UserId is { } id ? context.Users.GetValueOrDefault(id) : null;
                var isMine = context.Managed.Contains(c.MemberId);
                return new CallupDto(
                    c.MemberId,
                    user?.FirstName ?? member?.FirstName ?? string.Empty,
                    user?.LastName ?? member?.LastName ?? string.Empty,
                    c.Response,
                    c.RespondedAt,
                    c.Note,
                    isMine,
                    open && isMine);
            })
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToList();

        return new MatchDto(
            match.Id,
            match.SportId,
            category?.SportName ?? string.Empty,
            match.CategoryId,
            category?.Name ?? string.Empty,
            category?.Gender ?? default,
            match.StartsAt,
            match.MeetAt,
            match.Opponent,
            match.IsHome,
            match.Location,
            match.Notes,
            match.Status,
            match.CancelledAt,
            canManage,
            callups.Count(c => c.Response == CallupResponse.Confirmed),
            callups.Count(c => c.Response == CallupResponse.Declined),
            callups.Count(c => c.Response == CallupResponse.Pending),
            callups);
    }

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
