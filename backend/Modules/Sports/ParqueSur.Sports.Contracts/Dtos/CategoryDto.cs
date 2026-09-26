using ParqueSur.Shared.Enums;

namespace ParqueSur.Sports.Contracts.Dtos;

/// <param name="MinAge">Edad deportiva mínima (inclusive), o null si no hay límite.</param>
/// <param name="MaxAge">Edad deportiva máxima (inclusive), o null si no hay límite.</param>
public record CategoryDto(
    Guid Id,
    string Name,
    CategoryGender Gender,
    int? MinAge,
    int? MaxAge,
    bool IsActive);
