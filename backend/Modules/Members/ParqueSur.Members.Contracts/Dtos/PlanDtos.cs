using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <param name="IsPublic">Se ofrece en la autogestión. Los no públicos (p. ej. "Personal bonificado") solo los asigna un Admin.</param>
/// <param name="IsBonified">La cuota social no se cobra (el monto es informativo). Nunca es público.</param>
/// <param name="CurrentFee">Cuota vigente hoy, o null si todavía no hay ninguna.</param>
public record PlanDto(
    Guid Id,
    string Name,
    PlanKind Kind,
    string? Description,
    bool IsPublic,
    bool IsBonified,
    bool IsActive,
    PlanFeeDto? CurrentFee);

public record PlanFeeDto(
    Guid Id,
    decimal Amount,
    DateOnly ValidFrom);

public record CreatePlanRequest(
    string Name,
    PlanKind Kind,
    string? Description,
    bool IsPublic,
    bool IsBonified = false);

/// <summary>El tipo (Kind) no se puede cambiar: las afiliaciones existentes dependen de él.</summary>
public record UpdatePlanRequest(
    string Name,
    string? Description,
    bool IsPublic,
    bool IsBonified = false);

public record AddPlanFeeRequest(
    decimal Amount,
    DateOnly ValidFrom);
