using ParqueSur.Shared.ResultPattern;
using ParqueSur.Sports.Contracts.Dtos;

namespace ParqueSur.Sports.Contracts.Services;

public interface ISportsService
{
    Task<OperationResult<IReadOnlyList<SportDto>>> GetSportsAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<OperationResult<SportDto>> GetSportAsync(Guid sportId, bool includeInactive, CancellationToken cancellationToken);
    Task<OperationResult<SportDto>> CreateSportAsync(CreateSportRequest request, CancellationToken cancellationToken);
    Task<OperationResult<SportDto>> UpdateSportAsync(Guid sportId, UpdateSportRequest request, CancellationToken cancellationToken);
    Task<OperationResult<SportDto>> SetSportActiveAsync(Guid sportId, bool isActive, CancellationToken cancellationToken);
    Task<OperationResult<CategoryDto>> AddCategoryAsync(Guid sportId, SaveCategoryRequest request, CancellationToken cancellationToken);
    Task<OperationResult<CategoryDto>> UpdateCategoryAsync(Guid sportId, Guid categoryId, SaveCategoryRequest request, CancellationToken cancellationToken);
    Task<OperationResult<CategoryDto>> SetCategoryActiveAsync(Guid sportId, Guid categoryId, bool isActive, CancellationToken cancellationToken);
    Task<OperationResult<IReadOnlyList<SportFeeDto>>> GetFeesAsync(Guid sportId, CancellationToken cancellationToken);
    Task<OperationResult<SportFeeDto>> AddFeeAsync(Guid sportId, AddSportFeeRequest request, CancellationToken cancellationToken);
    Task<OperationResult<bool>> RemoveFeeAsync(Guid sportId, Guid feeId, CancellationToken cancellationToken);
}
