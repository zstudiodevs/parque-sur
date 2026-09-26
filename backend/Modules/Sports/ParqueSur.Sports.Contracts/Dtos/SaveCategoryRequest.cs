using ParqueSur.Shared.Enums;

namespace ParqueSur.Sports.Contracts.Dtos;

public record SaveCategoryRequest(
    string Name,
    CategoryGender Gender,
    int? MinAge,
    int? MaxAge);
