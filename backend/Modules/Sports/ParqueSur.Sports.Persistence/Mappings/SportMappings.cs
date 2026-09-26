using ParqueSur.Sports.Contracts.Dtos;
using ParqueSur.Sports.Domain.Entities;

namespace ParqueSur.Sports.Persistence.Mappings;

internal static class SportMappings
{
    public static SportDto ToDto(this Sport sport, DateOnly today, bool includeInactiveCategories) => new(
        sport.Id,
        sport.Name,
        sport.IsActive,
        sport.FeeAt(today)?.ToDto(),
        [.. sport.Categories
            .Where(c => includeInactiveCategories || c.IsActive)
            .OrderBy(c => c.Gender)
            .ThenBy(c => c.MinAge ?? int.MaxValue)
            .ThenBy(c => c.Name)
            .Select(c => c.ToDto())]);

    public static CategoryDto ToDto(this Category category) => new(
        category.Id,
        category.Name,
        category.Gender,
        category.MinAge,
        category.MaxAge,
        category.IsActive);

    public static SportFeeDto ToDto(this SportFee fee) => new(
        fee.Id,
        fee.Amount,
        fee.ValidFrom);
}
