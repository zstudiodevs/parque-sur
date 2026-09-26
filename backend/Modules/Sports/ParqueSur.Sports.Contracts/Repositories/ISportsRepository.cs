using ParqueSur.Sports.Contracts.Dtos;

namespace ParqueSur.Sports.Contracts.Repositories;

public interface ISportsRepository
{
    Task<IReadOnlyList<SportDto>> GetSports(bool includeInactive, CancellationToken cancellationToken);
    Task<SportDto> GetSport(Guid sportId, bool includeInactive, CancellationToken cancellationToken);
    Task<SportDto> CreateSport(CreateSportRequest request, CancellationToken cancellationToken);
    Task<SportDto> UpdateSport(Guid sportId, UpdateSportRequest request, CancellationToken cancellationToken);
    Task<SportDto> SetSportActive(Guid sportId, bool isActive, CancellationToken cancellationToken);
    Task<CategoryDto> AddCategory(Guid sportId, SaveCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryDto> UpdateCategory(Guid sportId, Guid categoryId, SaveCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryDto> SetCategoryActive(Guid sportId, Guid categoryId, bool isActive, CancellationToken cancellationToken);
    Task<IReadOnlyList<SportFeeDto>> GetFees(Guid sportId, CancellationToken cancellationToken);
    Task<SportFeeDto> AddFee(Guid sportId, AddSportFeeRequest request, CancellationToken cancellationToken);
    Task RemoveFee(Guid sportId, Guid feeId, CancellationToken cancellationToken);
}
