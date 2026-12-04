using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <summary>Alta de un integrante de la subcomisión de un deporte: el socio se identifica por el email de su cuenta.</summary>
/// <param name="From">Desde cuándo integra la subcomisión; hoy si no se indica.</param>
public record AssignCommitteeRequest(string Email, Guid SportId, DateOnly? From);

/// <summary>Integrante de la subcomisión de un deporte, con los datos de la persona (de Users) y del deporte (de Sports).</summary>
/// <param name="To">Último día en que la integró; null mientras sigue.</param>
/// <param name="IsCurrent">Vigente hoy (empezó y no terminó).</param>
public record CommitteeAssignmentDto(
    Guid Id,
    Guid MemberId,
    Guid UserId,
    string FirstName,
    string LastName,
    string Email,
    Guid SportId,
    string SportName,
    DateOnly From,
    DateOnly? To,
    bool IsCurrent);

/// <summary>Lo que el repositorio sabe de una asignación (los nombres los completa el servicio).</summary>
public record CommitteeAssignmentDataDto(
    Guid Id,
    Guid MemberId,
    Guid UserId,
    Guid SportId,
    DateOnly From,
    DateOnly? To);

/// <summary>Panel de la subcomisión: los deportes que el usuario gestiona hoy (vacío si no integra ninguna).</summary>
public record CommitteeDashboardDto(IReadOnlyList<CommitteeSportDto> Sports);

/// <summary>Un deporte con sus categorías activas y los inscriptos vivos (activos y pendientes) de cada una.</summary>
public record CommitteeSportDto(
    Guid SportId,
    string SportName,
    DateOnly From,
    int ActiveCount,
    int PendingCount,
    IReadOnlyList<CommitteeCategoryDto> Categories);

public record CommitteeCategoryDto(
    Guid CategoryId,
    string Name,
    CategoryGender Gender,
    int? MinAge,
    int? MaxAge,
    int ActiveCount,
    int PendingCount);
