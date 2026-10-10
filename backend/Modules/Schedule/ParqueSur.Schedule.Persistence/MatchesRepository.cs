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

internal class MatchesRepository(ILogger<MatchesRepository> logger, ScheduleDbContext dbContext, ClubClock clock) : IMatchesRepository
{
	public async Task<MatchDataDto> Get(Guid matchId, CancellationToken cancellationToken) =>
		(await Matches().AsNoTracking().SingleOrDefaultAsync(m => m.Id == matchId, cancellationToken)
			?? throw new MatchNotFoundException(matchId)).ToDto();

	public async Task<IReadOnlyList<MatchDataDto>> GetByCategory(Guid categoryId, DateTime? fromUtc, CancellationToken cancellationToken)
	{
		var query = Matches().AsNoTracking().Where(m => m.CategoryId == categoryId);
		if (fromUtc is not null)
			query = query.Where(m => m.StartsAt >= fromUtc);
		return await ToDtos(query, cancellationToken);
	}

	public async Task<IReadOnlyList<MatchDataDto>> GetUpcoming(
		IReadOnlyCollection<Guid> memberIds, IReadOnlyCollection<Guid> categoryIds, DateTime fromUtc, CancellationToken cancellationToken)
	{
		if (memberIds.Count == 0 && categoryIds.Count == 0)
			return [];

		var members = memberIds.ToArray();
		var categories = categoryIds.ToArray();
		return await ToDtos(
			Matches().AsNoTracking().Where(m => m.StartsAt >= fromUtc
				&& (categories.Contains(m.CategoryId) || m.Callups.Any(c => members.Contains(c.MemberId)))),
			cancellationToken);
	}

	public async Task<MatchDataDto> Create(
		Guid sportId, Guid categoryId, MatchDetails details, IReadOnlyCollection<Guid> calledMemberIds, Guid createdByUserId,
		CancellationToken cancellationToken)
	{
		var match = Match.Create(
			sportId, categoryId, details.StartsAt, details.MeetAt, details.Opponent, details.IsHome, details.Location, details.Notes,
			calledMemberIds, createdByUserId, clock.UtcNow);
		dbContext.Matches.Add(match);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogMatchSaved(match.Id, categoryId, match.Callups.Count);
		return match.ToDto();
	}

	public Task<MatchDataDto> Update(Guid matchId, MatchDetails details, CancellationToken cancellationToken) =>
		Change(matchId, match => match.Update(
			details.StartsAt, details.MeetAt, details.Opponent, details.IsHome, details.Location, details.Notes, clock.UtcNow),
			cancellationToken);

	public Task<MatchDataDto> SetCallups(Guid matchId, IReadOnlyCollection<Guid> memberIds, CancellationToken cancellationToken) =>
		Change(matchId, match => match.SetCallups(memberIds, clock.UtcNow), cancellationToken);

	public async Task<MatchDataDto> Cancel(Guid matchId, CancellationToken cancellationToken)
	{
		var result = await Change(matchId, match => match.Cancel(clock.UtcNow), cancellationToken);
		logger.LogMatchCancelled(matchId);
		return result;
	}

	public async Task<IReadOnlyList<MatchDataDto>> GetDueForReminder(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
		await ToDtos(
			Matches().AsNoTracking().Where(m => m.Status == MatchStatus.Scheduled
				&& m.ReminderSentAt == null
				&& m.StartsAt > fromUtc
				&& m.StartsAt < toUtc),
			cancellationToken);

	public async Task MarkReminded(Guid matchId, CancellationToken cancellationToken)
	{
		var match = await dbContext.Matches.SingleOrDefaultAsync(m => m.Id == matchId, cancellationToken)
			?? throw new MatchNotFoundException(matchId);
		match.MarkReminded(clock.UtcNow);
		await dbContext.SaveChangesAsync(cancellationToken);
	}

	public async Task<MatchDataDto> Respond(
		Guid matchId, Guid memberId, CallupResponse response, string? note, Guid respondedByUserId, CancellationToken cancellationToken)
	{
		var result = await Change(matchId, match => match.Respond(memberId, response, note, respondedByUserId, clock.UtcNow), cancellationToken);
		logger.LogCallupResponded(memberId, response, matchId);
		return result;
	}

	private async Task<MatchDataDto> Change(Guid matchId, Action<Match> change, CancellationToken cancellationToken)
	{
		var match = await Matches().SingleOrDefaultAsync(m => m.Id == matchId, cancellationToken)
			?? throw new MatchNotFoundException(matchId);
		change(match);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogMatchSaved(match.Id, match.CategoryId, match.Callups.Count);
		return match.ToDto();
	}

	private IQueryable<Match> Matches() => dbContext.Matches.Include(m => m.Callups);

	private static async Task<IReadOnlyList<MatchDataDto>> ToDtos(IQueryable<Match> query, CancellationToken cancellationToken) =>
		[.. (await query.OrderBy(m => m.StartsAt).ToListAsync(cancellationToken)).Select(m => m.ToDto())];
}
