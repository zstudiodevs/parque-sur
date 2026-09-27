using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Sports.Contracts.Dtos;
using ParqueSur.Sports.Contracts.Repositories;
using ParqueSur.Sports.Domain.Entities;
using ParqueSur.Sports.Persistence.Exceptions;
using ParqueSur.Sports.Persistence.Extensions;
using ParqueSur.Sports.Persistence.Mappings;
using ParqueSur.Shared.Time;

namespace ParqueSur.Sports.Persistence;

internal class SportsRepository(
	ILogger<SportsRepository> logger,
	SportsDbContext dbContext,
	ClubClock clock) : ISportsRepository
{
	// Errores de SQL Server por clave duplicada en un índice único
	private static readonly int[] UniqueViolationErrors = [2601, 2627];

	public async Task<IReadOnlyList<SportDto>> GetSports(bool includeInactive, CancellationToken cancellationToken)
	{
		var sports = await SportsWithChildren()
			.AsNoTracking()
			.Where(s => includeInactive || s.IsActive)
			.OrderBy(s => s.Name)
			.ToListAsync(cancellationToken);

		var today = clock.Today;
		return [.. sports.Select(s => s.ToDto(today, includeInactive))];
	}

	public async Task<SportDto> GetSport(Guid sportId, bool includeInactive, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		if (!includeInactive && !sport.IsActive)
			throw new SportNotFoundException(sportId);

		return sport.ToDto(clock.Today, includeInactive);
	}

	public async Task<SportDto> CreateSport(CreateSportRequest request, CancellationToken cancellationToken)
	{
		var sport = Sport.Create(request.Name);
		await EnsureUniqueName(sport.Name, sport.Id, cancellationToken);

		dbContext.Sports.Add(sport);
		await SaveChanges(cancellationToken);

		logger.LogSportCreated(sport.Id);
		return sport.ToDto(clock.Today, includeInactiveCategories: true);
	}

	public async Task<SportDto> UpdateSport(Guid sportId, UpdateSportRequest request, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		sport.SetName(request.Name);
		await EnsureUniqueName(sport.Name, sport.Id, cancellationToken);

		await SaveChanges(cancellationToken);

		logger.LogSportUpdated(sport.Id);
		return sport.ToDto(clock.Today, includeInactiveCategories: true);
	}

	public async Task<SportDto> SetSportActive(Guid sportId, bool isActive, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		if (isActive)
			sport.Activate();
		else
			sport.Deactivate();

		await SaveChanges(cancellationToken);

		logger.LogSportUpdated(sport.Id);
		return sport.ToDto(clock.Today, includeInactiveCategories: true);
	}

	public async Task<CategoryDto> AddCategory(Guid sportId, SaveCategoryRequest request, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		var category = sport.AddCategory(request.Name, request.Gender, request.MinAge, request.MaxAge);

		await SaveChanges(cancellationToken);

		logger.LogCategorySaved(category.Id, sport.Id);
		return category.ToDto();
	}

	public async Task<CategoryDto> UpdateCategory(Guid sportId, Guid categoryId, SaveCategoryRequest request, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		var category = sport.FindCategory(categoryId) ?? throw new CategoryNotFoundException(categoryId);
		sport.UpdateCategory(category, request.Name, request.Gender, request.MinAge, request.MaxAge);

		await SaveChanges(cancellationToken);

		logger.LogCategorySaved(category.Id, sport.Id);
		return category.ToDto();
	}

	public async Task<CategoryDto> SetCategoryActive(Guid sportId, Guid categoryId, bool isActive, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		var category = sport.FindCategory(categoryId) ?? throw new CategoryNotFoundException(categoryId);
		if (isActive)
			category.Activate();
		else
			category.Deactivate();

		await SaveChanges(cancellationToken);

		logger.LogCategorySaved(category.Id, sport.Id);
		return category.ToDto();
	}

	public async Task<IReadOnlyList<SportFeeDto>> GetFees(Guid sportId, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		return [.. sport.Fees.OrderByDescending(f => f.ValidFrom).Select(f => f.ToDto())];
	}

	public async Task<SportFeeDto> AddFee(Guid sportId, AddSportFeeRequest request, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		var fee = sport.AddFee(request.Amount, request.ValidFrom);

		await SaveChanges(cancellationToken);

		logger.LogSportFeeAdded(fee.Id, sport.Id, fee.ValidFrom);
		return fee.ToDto();
	}

	public async Task RemoveFee(Guid sportId, Guid feeId, CancellationToken cancellationToken)
	{
		var sport = await FindSport(sportId, cancellationToken);
		var fee = sport.FindFee(feeId) ?? throw new SportFeeNotFoundException(feeId);
		sport.RemoveFee(fee, clock.Today);

		await SaveChanges(cancellationToken);

		logger.LogSportFeeRemoved(fee.Id, sport.Id);
	}

	private IQueryable<Sport> SportsWithChildren() => dbContext.Sports
		.Include(s => s.Categories)
		.Include(s => s.Fees)
		.AsSplitQuery();

	private async Task<Sport> FindSport(Guid sportId, CancellationToken cancellationToken) =>
		await SportsWithChildren().SingleOrDefaultAsync(s => s.Id == sportId, cancellationToken)
			?? throw new SportNotFoundException(sportId);

	private async Task EnsureUniqueName(string name, Guid sportId, CancellationToken cancellationToken)
	{
		// La collation de la BD no distingue mayúsculas: "Hockey" y "hockey" chocan
		if (await dbContext.Sports.AnyAsync(s => s.Name == name && s.Id != sportId, cancellationToken))
			throw new SportNameAlreadyExistsException(name);
	}

	private async Task SaveChanges(CancellationToken cancellationToken)
	{
		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && UniqueViolationErrors.Contains(sql.Number))
		{
			throw new SportsUniqueConstraintException(sql);
		}
	}
}
