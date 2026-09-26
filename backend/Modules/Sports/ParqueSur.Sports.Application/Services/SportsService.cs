using Microsoft.Extensions.Logging;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Sports.Application.Extensions;
using ParqueSur.Sports.Contracts.Dtos;
using ParqueSur.Sports.Contracts.Repositories;
using ParqueSur.Sports.Contracts.Services;

namespace ParqueSur.Sports.Application.Services;

internal class SportsService(
    ILogger<SportsService> logger,
    ISportsRepository sportsRepository) : ISportsService
{
    public Task<OperationResult<IReadOnlyList<SportDto>>> GetSportsAsync(bool includeInactive, CancellationToken cancellationToken) =>
        Run(nameof(GetSportsAsync), null, () => sportsRepository.GetSports(includeInactive, cancellationToken));

    public Task<OperationResult<SportDto>> GetSportAsync(Guid sportId, bool includeInactive, CancellationToken cancellationToken) =>
        Run(nameof(GetSportAsync), sportId, () => sportsRepository.GetSport(sportId, includeInactive, cancellationToken));

    public Task<OperationResult<SportDto>> CreateSportAsync(CreateSportRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CreateSportAsync), null, () => sportsRepository.CreateSport(request, cancellationToken));

    public Task<OperationResult<SportDto>> UpdateSportAsync(Guid sportId, UpdateSportRequest request, CancellationToken cancellationToken) =>
        Run(nameof(UpdateSportAsync), sportId, () => sportsRepository.UpdateSport(sportId, request, cancellationToken));

    public Task<OperationResult<SportDto>> SetSportActiveAsync(Guid sportId, bool isActive, CancellationToken cancellationToken) =>
        Run(nameof(SetSportActiveAsync), sportId, () => sportsRepository.SetSportActive(sportId, isActive, cancellationToken));

    public Task<OperationResult<CategoryDto>> AddCategoryAsync(Guid sportId, SaveCategoryRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddCategoryAsync), sportId, () => sportsRepository.AddCategory(sportId, request, cancellationToken));

    public Task<OperationResult<CategoryDto>> UpdateCategoryAsync(Guid sportId, Guid categoryId, SaveCategoryRequest request, CancellationToken cancellationToken) =>
        Run(nameof(UpdateCategoryAsync), sportId, () => sportsRepository.UpdateCategory(sportId, categoryId, request, cancellationToken));

    public Task<OperationResult<CategoryDto>> SetCategoryActiveAsync(Guid sportId, Guid categoryId, bool isActive, CancellationToken cancellationToken) =>
        Run(nameof(SetCategoryActiveAsync), sportId, () => sportsRepository.SetCategoryActive(sportId, categoryId, isActive, cancellationToken));

    public Task<OperationResult<IReadOnlyList<SportFeeDto>>> GetFeesAsync(Guid sportId, CancellationToken cancellationToken) =>
        Run(nameof(GetFeesAsync), sportId, () => sportsRepository.GetFees(sportId, cancellationToken));

    public Task<OperationResult<SportFeeDto>> AddFeeAsync(Guid sportId, AddSportFeeRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddFeeAsync), sportId, () => sportsRepository.AddFee(sportId, request, cancellationToken));

    public Task<OperationResult<bool>> RemoveFeeAsync(Guid sportId, Guid feeId, CancellationToken cancellationToken) =>
        Run(nameof(RemoveFeeAsync), sportId, async () =>
        {
            await sportsRepository.RemoveFee(sportId, feeId, cancellationToken);
            return true;
        });

    /// <summary>Ejecuta la operación y traduce las excepciones de dominio/persistencia a un resultado fallido.</summary>
    private async Task<OperationResult<T>> Run<T>(string operation, Guid? sportId, Func<Task<T>> action)
    {
        try
        {
            return OperationResult<T>.Success(await action());
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogSportsOperationFailed(operation, sportId, ex);
            return OperationResult<T>.Failure(ex);
        }
    }
}
