using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Schedule.Domain.Entities;
using ParqueSur.Schedule.Persistence.Exceptions;
using ParqueSur.Schedule.Persistence.Extensions;
using ParqueSur.Schedule.Persistence.Mappings;
using ParqueSur.Shared.Time;

namespace ParqueSur.Schedule.Persistence;

internal class SportEventsRepository(ILogger<SportEventsRepository> logger, ScheduleDbContext dbContext, ClubClock clock)
    : ISportEventsRepository
{
    public async Task<SportEventDataDto> Get(Guid eventId, CancellationToken cancellationToken) =>
        (await Events().AsNoTracking().SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken)
            ?? throw new SportEventNotFoundException(eventId)).ToDto();

    public async Task<IReadOnlyList<SportEventDataDto>> GetBySport(Guid sportId, DateTime? fromUtc, CancellationToken cancellationToken)
    {
        var query = Events().AsNoTracking().Where(e => e.SportId == sportId);
        if (fromUtc is not null)
            query = query.Where(e => e.StartsAt >= fromUtc);
        return await ToDtos(query, cancellationToken);
    }

    public async Task<IReadOnlyList<SportEventDataDto>> GetUpcoming(
        IReadOnlyCollection<Guid> sportIds,
        IReadOnlyCollection<(Guid SportId, Guid CategoryId)> playerCategories,
        DateTime fromUtc,
        CancellationToken cancellationToken)
    {
        if (sportIds.Count == 0 && playerCategories.Count == 0)
            return [];

        var managedSports = sportIds.ToArray();
        // Cada categoría es de un solo deporte: alcanza con comparar por separado
        var playerSports = playerCategories.Select(p => p.SportId).Distinct().ToArray();
        var playerCategoryIds = playerCategories.Select(p => p.CategoryId).Distinct().ToArray();
        return await ToDtos(
            Events().AsNoTracking().Where(e => e.StartsAt >= fromUtc
                && (managedSports.Contains(e.SportId)
                    || (playerSports.Contains(e.SportId)
                        && (!e.Categories.Any() || e.Categories.Any(c => playerCategoryIds.Contains(c.CategoryId)))))),
            cancellationToken);
    }

    public async Task<SportEventDataDto> Create(
        Guid sportId, SportEventDetails details, Guid createdByUserId, CancellationToken cancellationToken)
    {
        var sportEvent = SportEvent.Create(
            sportId, details.CategoryIds, details.Title, details.Description, details.StartsAt, details.EndsAt, details.Location,
            createdByUserId, clock.UtcNow);
        dbContext.SportEvents.Add(sportEvent);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogSportEventSaved(sportEvent.Id, sportId);
        return sportEvent.ToDto();
    }

    public Task<SportEventDataDto> Update(Guid eventId, SportEventDetails details, CancellationToken cancellationToken) =>
        Change(eventId, e => e.Update(
            details.CategoryIds, details.Title, details.Description, details.StartsAt, details.EndsAt, details.Location, clock.UtcNow),
            cancellationToken);

    public async Task<SportEventDataDto> Cancel(Guid eventId, CancellationToken cancellationToken)
    {
        var result = await Change(eventId, e => e.Cancel(clock.UtcNow), cancellationToken);
        logger.LogSportEventCancelled(eventId);
        return result;
    }

    public async Task<SportEventDataDto> Respond(
        Guid eventId, Guid memberId, CallupResponse response, Guid respondedByUserId, CancellationToken cancellationToken)
    {
        var result = await Change(eventId, e => e.Respond(memberId, response, respondedByUserId, clock.UtcNow), cancellationToken);
        logger.LogSportEventResponded(memberId, response, eventId);
        return result;
    }

    private async Task<SportEventDataDto> Change(Guid eventId, Action<SportEvent> change, CancellationToken cancellationToken)
    {
        var sportEvent = await Events().SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken)
            ?? throw new SportEventNotFoundException(eventId);
        change(sportEvent);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogSportEventSaved(sportEvent.Id, sportEvent.SportId);
        return sportEvent.ToDto();
    }

    private IQueryable<SportEvent> Events() =>
        dbContext.SportEvents.Include(e => e.Categories).Include(e => e.Responses).AsSplitQuery();

    private static async Task<IReadOnlyList<SportEventDataDto>> ToDtos(IQueryable<SportEvent> query, CancellationToken cancellationToken) =>
        [.. (await query.OrderBy(e => e.StartsAt).ToListAsync(cancellationToken)).Select(e => e.ToDto())];
}
