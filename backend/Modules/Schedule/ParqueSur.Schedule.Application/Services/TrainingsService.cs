using Microsoft.Extensions.Logging;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Schedule.Application.Exceptions;
using ParqueSur.Schedule.Application.Extensions;
using ParqueSur.Schedule.Application.Notifications;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Schedule.Application.Services;

/// <summary>
/// Casos de uso de los entrenamientos. Quién entrena qué categoría y quién juega en ella lo sabe Members
/// (<see cref="IMembersDirectory"/>); la categoría y su deporte, Sports; los nombres, Users y Members.
/// </summary>
internal class TrainingsService(
    ILogger<TrainingsService> logger,
    ITrainingsRepository trainingsRepository,
    IMembersDirectory membersDirectory,
    IUserDirectory userDirectory,
    ISportsCatalog sportsCatalog,
    ScheduleNotifier notifier,
    ClubClock clock) : ITrainingsService
{
    /// <summary>Máximo de días hacia adelante que se pueden pedir.</summary>
    public const int MaxDays = 28;

    public Task<OperationResult<IReadOnlyList<TrainingOccurrenceDto>>> GetMyUpcomingAsync(
        Guid userId, bool isAdmin, int days, CancellationToken cancellationToken) =>
        Run(nameof(GetMyUpcomingAsync), userId, async () =>
        {
            var coached = (await membersDirectory.GetCurrentCoachCategoryIds(userId, cancellationToken)).ToHashSet();
            var managed = await membersDirectory.GetManagedMemberIds(userId, cancellationToken);
            var played = await membersDirectory.GetActiveCategories(managed, cancellationToken);
            var slots = await trainingsRepository.GetByCategories([.. coached.Concat(played.Select(p => p.CategoryId)).Distinct()], cancellationToken);
            var categories = await Categories(slots.Select(s => s.CategoryId), cancellationToken);
            var names = await Names(played.Select(p => p.MemberId), cancellationToken);

            var today = clock.Today;
            var dates = Enumerable.Range(0, Math.Clamp(days, 1, MaxDays)).Select(today.AddDays).ToList();
            IReadOnlyList<TrainingOccurrenceDto> occurrences =
            [
                .. slots
                    .Where(s => categories.ContainsKey(s.CategoryId))
                    .SelectMany(slot => dates
                        .Where(date => date.DayOfWeek == slot.DayOfWeek)
                        .Select(date =>
                        {
                            var category = categories[slot.CategoryId];
                            var cancellation = slot.Cancellations.FirstOrDefault(c => c.Date == date);
                            return new TrainingOccurrenceDto(
                                slot.Id,
                                slot.SportId,
                                category.SportName,
                                slot.CategoryId,
                                category.Name,
                                category.Gender,
                                date,
                                slot.StartTime,
                                slot.EndTime,
                                slot.Location,
                                cancellation is not null,
                                cancellation?.Reason,
                                isAdmin || coached.Contains(slot.CategoryId),
                                [.. played.Where(p => p.CategoryId == slot.CategoryId)
                                    .Select(p => names.GetValueOrDefault(p.MemberId, string.Empty))
                                    .Where(n => n.Length > 0)
                                    .Order()]);
                        }))
                    .OrderBy(o => o.Date)
                    .ThenBy(o => o.StartTime),
            ];
            return occurrences;
        });

    public Task<OperationResult<IReadOnlyList<TrainingSlotDto>>> GetByCategoryAsync(
        Guid userId, bool isAdmin, Guid categoryId, CancellationToken cancellationToken) =>
        Run(nameof(GetByCategoryAsync), categoryId, async () =>
        {
            await RequireManager(userId, isAdmin, categoryId, cancellationToken);
            var slots = await trainingsRepository.GetByCategories([categoryId], cancellationToken);
            var categories = await Categories([categoryId], cancellationToken);
            return (IReadOnlyList<TrainingSlotDto>)[.. slots.Select(s => ToDto(s, categories))];
        });

    public Task<OperationResult<TrainingSlotDto>> CreateAsync(
        Guid userId, bool isAdmin, CreateTrainingSlotRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CreateAsync), request.CategoryId, async () =>
        {
            await RequireManager(userId, isAdmin, request.CategoryId, cancellationToken);
            var categories = await Categories([request.CategoryId], cancellationToken);
            var category = categories.GetValueOrDefault(request.CategoryId) ?? throw new MatchCategoryNotFoundException(request.CategoryId);
            if (!category.IsAvailable)
                throw new MatchCategoryNotAvailableException(category.Id);

            var slot = ToDto(await trainingsRepository.Create(
                category.SportId, category.Id, request.DayOfWeek, request.StartTime, request.EndTime, request.Location, userId,
                cancellationToken), categories);
            await notifier.TrainingScheduledAsync(slot, await Players(slot.CategoryId, cancellationToken), isNew: true, userId);
            return slot;
        });

    public Task<OperationResult<TrainingSlotDto>> UpdateAsync(
        Guid userId, bool isAdmin, Guid slotId, UpdateTrainingSlotRequest request, CancellationToken cancellationToken) =>
        Run(nameof(UpdateAsync), slotId, async () =>
        {
            var before = await RequireSlot(userId, isAdmin, slotId, cancellationToken);
            var slot = ToDto(await trainingsRepository.Update(
                slotId, request.DayOfWeek, request.StartTime, request.EndTime, request.Location, cancellationToken),
                await Categories([before.CategoryId], cancellationToken));

            if (before.DayOfWeek != slot.DayOfWeek || before.StartTime != slot.StartTime || before.EndTime != slot.EndTime
                || before.Location != slot.Location)
                await notifier.TrainingScheduledAsync(slot, await Players(slot.CategoryId, cancellationToken), isNew: false, userId);
            return slot;
        });

    public Task<OperationResult<bool>> DeleteAsync(Guid userId, bool isAdmin, Guid slotId, CancellationToken cancellationToken) =>
        Run(nameof(DeleteAsync), slotId, async () =>
        {
            var before = await RequireSlot(userId, isAdmin, slotId, cancellationToken);
            var slot = ToDto(await trainingsRepository.Delete(slotId, cancellationToken), await Categories([before.CategoryId], cancellationToken));
            await notifier.TrainingRemovedAsync(slot, await Players(slot.CategoryId, cancellationToken), userId);
            return true;
        });

    public Task<OperationResult<TrainingSlotDto>> CancelAsync(
        Guid userId, bool isAdmin, Guid slotId, CancelTrainingRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CancelAsync), slotId, async () =>
        {
            var before = await RequireSlot(userId, isAdmin, slotId, cancellationToken);
            var slot = ToDto(await trainingsRepository.Cancel(slotId, request.Date, request.Reason, userId, cancellationToken),
                await Categories([before.CategoryId], cancellationToken));
            await notifier.TrainingCancelledAsync(slot, request.Date, request.Reason, await Players(slot.CategoryId, cancellationToken), userId);
            return slot;
        });

    public Task<OperationResult<TrainingSlotDto>> RestoreAsync(
        Guid userId, bool isAdmin, Guid slotId, DateOnly date, CancellationToken cancellationToken) =>
        Run(nameof(RestoreAsync), slotId, async () =>
        {
            var before = await RequireSlot(userId, isAdmin, slotId, cancellationToken);
            var slot = ToDto(await trainingsRepository.Restore(slotId, date, cancellationToken), await Categories([before.CategoryId], cancellationToken));
            await notifier.TrainingRestoredAsync(slot, date, await Players(slot.CategoryId, cancellationToken), userId);
            return slot;
        });

    // --- Ayudas ------------------------------------------------------------------------------------

    private async Task RequireManager(Guid userId, bool isAdmin, Guid categoryId, CancellationToken cancellationToken)
    {
        if (!isAdmin && await membersDirectory.GetCurrentCoachRole(userId, categoryId, cancellationToken) is null)
            throw new NotMatchManagerException(categoryId);
    }

    private async Task<TrainingSlotDataDto> RequireSlot(Guid userId, bool isAdmin, Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await trainingsRepository.Get(slotId, cancellationToken);
        await RequireManager(userId, isAdmin, slot.CategoryId, cancellationToken);
        return slot;
    }

    private async Task<IReadOnlyDictionary<Guid, CategoryInfoDto>> Categories(IEnumerable<Guid> categoryIds, CancellationToken cancellationToken) =>
        (await sportsCatalog.GetCategories(categoryIds.Distinct(), cancellationToken)).ToDictionary(c => c.Id);

    /// <summary>Los jugadores activos de la categoría (para avisarles).</summary>
    private async Task<IReadOnlyList<MemberInfoDto>> Players(Guid categoryId, CancellationToken cancellationToken) =>
        await membersDirectory.GetMembers(await membersDirectory.GetActivePlayerMemberIds(categoryId, cancellationToken), cancellationToken);

    /// <summary>"Juana Pérez" de cada miembro (de Users si tiene cuenta).</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> Names(IEnumerable<Guid> memberIds, CancellationToken cancellationToken)
    {
        var members = await membersDirectory.GetMembers(memberIds, cancellationToken);
        var users = (await userDirectory.GetByIds(members.Where(m => m.UserId is not null).Select(m => m.UserId!.Value), cancellationToken))
            .ToDictionary(u => u.Id);
        return members.ToDictionary(
            m => m.MemberId,
            m => m.UserId is { } id
                ? users.TryGetValue(id, out var user) ? $"{user.FirstName} {user.LastName}" : string.Empty
                : $"{m.FirstName} {m.LastName}".Trim());
    }

    private static TrainingSlotDto ToDto(TrainingSlotDataDto slot, IReadOnlyDictionary<Guid, CategoryInfoDto> categories)
    {
        var category = categories.GetValueOrDefault(slot.CategoryId);
        return new TrainingSlotDto(
            slot.Id,
            slot.SportId,
            category?.SportName ?? string.Empty,
            slot.CategoryId,
            category?.Name ?? string.Empty,
            category?.Gender ?? default,
            slot.DayOfWeek,
            slot.StartTime,
            slot.EndTime,
            slot.Location,
            slot.Cancellations);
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
