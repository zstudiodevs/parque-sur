using Microsoft.EntityFrameworkCore;
using ParqueSur.Sports.Contracts.Catalog;

namespace ParqueSur.Sports.Persistence;

/// <summary>Consultas de solo lectura del catálogo deportivo para otros módulos.</summary>
internal class SportsCatalog(SportsDbContext dbContext) : ISportsCatalog
{
	private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

	public async Task<IReadOnlyList<CategoryInfoDto>> GetCategories(IEnumerable<Guid> categoryIds, CancellationToken cancellationToken)
	{
		var ids = categoryIds.Distinct().ToArray();
		if (ids.Length == 0)
			return [];

		return await dbContext.Sports
			.AsNoTracking()
			.SelectMany(s => s.Categories
				.Where(c => ids.Contains(c.Id))
				.Select(c => new CategoryInfoDto(
					c.Id, s.Id, s.Name, c.Name, c.Gender, c.MinAge, c.MaxAge, s.IsActive && c.IsActive)))
			.ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<SportCatalogDto>> GetAllSports(CancellationToken cancellationToken)
	{
		var sports = await dbContext.Sports
			.AsNoTracking()
			.Include(s => s.Categories)
			.OrderBy(s => s.Name)
			.ToListAsync(cancellationToken);

		return [.. sports.Select(s => new SportCatalogDto(
			s.Id,
			s.Name,
			s.IsActive,
			[.. s.Categories
				.OrderBy(c => c.Gender)
				.ThenBy(c => c.MinAge ?? int.MaxValue)
				.ThenBy(c => c.Name)
				.Select(c => new CategoryCatalogDto(c.Id, c.Name, c.Gender, c.MinAge, c.MaxAge, c.IsActive))]))];
	}

	public async Task<IReadOnlyList<SportInfoDto>> GetSports(IEnumerable<Guid> sportIds, CancellationToken cancellationToken)
	{
		var ids = sportIds.Distinct().ToArray();
		if (ids.Length == 0)
			return [];

		var today = Today;
		return await dbContext.Sports
			.AsNoTracking()
			.Where(s => ids.Contains(s.Id))
			.Select(s => new SportInfoDto(
				s.Id,
				s.Name,
				s.IsActive,
				s.Fees
					.Where(f => f.ValidFrom <= today)
					.OrderByDescending(f => f.ValidFrom)
					.Select(f => (decimal?)f.Amount)
					.FirstOrDefault()))
			.ToListAsync(cancellationToken);
	}
}
