using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Schedule.Domain.Entities;
using ParqueSur.Schedule.Persistence.Exceptions;
using ParqueSur.Schedule.Persistence.Extensions;
using ParqueSur.Shared.Time;

namespace ParqueSur.Schedule.Persistence;

internal class TrainingsRepository(ILogger<TrainingsRepository> logger, ScheduleDbContext dbContext, ClubClock clock) : ITrainingsRepository
{
	public async Task<TrainingSlotDataDto> Get(Guid slotId, CancellationToken cancellationToken) =>
		ToDto(await Find(slotId, tracking: false, cancellationToken));

	public async Task<IReadOnlyList<TrainingSlotDataDto>> GetByCategories(IReadOnlyCollection<Guid> categoryIds, CancellationToken cancellationToken)
	{
		if (categoryIds.Count == 0)
			return [];

		var ids = categoryIds.ToArray();
		var slots = await dbContext.TrainingSlots
			.AsNoTracking()
			.Include(s => s.Cancellations)
			.Where(s => ids.Contains(s.CategoryId))
			.ToListAsync(cancellationToken);
		// El orden de la semana empieza el lunes
		return [.. slots
			.OrderBy(s => ((int)s.DayOfWeek + 6) % 7)
			.ThenBy(s => s.StartTime)
			.Select(ToDto)];
	}

	public async Task<TrainingSlotDataDto> Create(
		Guid sportId, Guid categoryId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, string? location, Guid createdByUserId,
		CancellationToken cancellationToken)
	{
		var slot = TrainingSlot.Create(sportId, categoryId, dayOfWeek, startTime, endTime, location, createdByUserId);
		dbContext.TrainingSlots.Add(slot);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogTrainingSlotSaved(slot.Id, categoryId);
		return ToDto(slot);
	}

	public Task<TrainingSlotDataDto> Update(
		Guid slotId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, string? location, CancellationToken cancellationToken) =>
		Change(slotId, slot => slot.Update(dayOfWeek, startTime, endTime, location), cancellationToken);

	public async Task<TrainingSlotDataDto> Delete(Guid slotId, CancellationToken cancellationToken)
	{
		var slot = await Find(slotId, tracking: true, cancellationToken);
		var result = ToDto(slot);
		dbContext.TrainingSlots.Remove(slot);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogTrainingSlotDeleted(slotId);
		return result;
	}

	public Task<TrainingSlotDataDto> Cancel(
		Guid slotId, DateOnly date, string? reason, Guid cancelledByUserId, CancellationToken cancellationToken) =>
		Change(slotId, slot => slot.Cancel(date, reason, cancelledByUserId, clock.Today, clock.UtcNow), cancellationToken);

	public Task<TrainingSlotDataDto> Restore(Guid slotId, DateOnly date, CancellationToken cancellationToken) =>
		Change(slotId, slot => slot.Restore(date, clock.Today), cancellationToken);

	private async Task<TrainingSlotDataDto> Change(Guid slotId, Action<TrainingSlot> change, CancellationToken cancellationToken)
	{
		var slot = await Find(slotId, tracking: true, cancellationToken);
		change(slot);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogTrainingSlotSaved(slot.Id, slot.CategoryId);
		return ToDto(slot);
	}

	private async Task<TrainingSlot> Find(Guid slotId, bool tracking, CancellationToken cancellationToken)
	{
		var query = dbContext.TrainingSlots.Include(s => s.Cancellations).AsQueryable();
		if (!tracking)
			query = query.AsNoTracking();
		return await query.SingleOrDefaultAsync(s => s.Id == slotId, cancellationToken)
			?? throw new TrainingSlotNotFoundException(slotId);
	}

	/// <summary>Con los días suspendidos de hoy en adelante (los pasados no le importan a nadie).</summary>
	private TrainingSlotDataDto ToDto(TrainingSlot slot)
	{
		var today = clock.Today;
		return new TrainingSlotDataDto(
			slot.Id,
			slot.SportId,
			slot.CategoryId,
			slot.DayOfWeek,
			slot.StartTime,
			slot.EndTime,
			slot.Location,
			[.. slot.Cancellations
				.Where(c => c.Date >= today)
				.OrderBy(c => c.Date)
				.Select(c => new TrainingCancellationDto(c.Date, c.Reason))]);
	}
}
