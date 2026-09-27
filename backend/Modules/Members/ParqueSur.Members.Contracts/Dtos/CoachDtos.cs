using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <summary>Alta de un entrenador en una categoría: el socio se identifica por el email de su cuenta.</summary>
/// <param name="From">Desde cuándo entrena la categoría; hoy si no se indica.</param>
public record AssignCoachRequest(string Email, Guid CategoryId, CoachRole Role, DateOnly? From);

/// <summary>
/// Asignación de un entrenador a una categoría, con los datos de la persona (de Users) y de la categoría (de Sports).
/// </summary>
/// <param name="To">Último día en que entrenó la categoría; null mientras sigue.</param>
/// <param name="IsCurrent">Vigente hoy (empezó y no terminó).</param>
public record CoachAssignmentDto(
    Guid Id,
    Guid MemberId,
    Guid UserId,
    string FirstName,
    string LastName,
    string Email,
    Guid SportId,
    string SportName,
    Guid CategoryId,
    string CategoryName,
    CategoryGender CategoryGender,
    CoachRole Role,
    DateOnly From,
    DateOnly? To,
    bool IsCurrent);

/// <summary>Panel del entrenador: sus categorías vigentes agrupadas por deporte, con los inscriptos de cada una.</summary>
public record CoachDashboardDto(IReadOnlyList<CoachSportDto> Sports);

/// <param name="ActiveCount">Inscriptos activos sumando las categorías del entrenador en este deporte.</param>
public record CoachSportDto(
    Guid SportId,
    string SportName,
    int ActiveCount,
    int PendingCount,
    IReadOnlyList<CoachCategoryDto> Categories);

/// <param name="IsActive">La categoría y su deporte siguen activos en Sports.</param>
public record CoachCategoryDto(
    Guid CategoryId,
    string Name,
    CategoryGender Gender,
    int? MinAge,
    int? MaxAge,
    bool IsActive,
    CoachRole Role,
    DateOnly From,
    int ActiveCount,
    int PendingCount);

/// <summary>Lo que el repositorio sabe de una asignación (los nombres los completa el servicio).</summary>
public record CoachAssignmentDataDto(
    Guid Id,
    Guid MemberId,
    Guid UserId,
    Guid SportId,
    Guid CategoryId,
    CoachRole Role,
    DateOnly From,
    DateOnly? To);
