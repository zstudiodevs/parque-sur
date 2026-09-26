namespace ParqueSur.Sports.Contracts.Dtos;

/// <param name="CurrentFee">Arancel vigente hoy, o null si todavía no hay ninguno.</param>
public record SportDto(
    Guid Id,
    string Name,
    bool IsActive,
    SportFeeDto? CurrentFee,
    IReadOnlyList<CategoryDto> Categories);
