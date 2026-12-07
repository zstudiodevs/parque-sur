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

/// <summary>
/// Plantel de una categoría que entrena el usuario de la sesión (o de un deporte cuya subcomisión integra): los socios
/// con inscripción activa o pendiente, con sus datos de contacto (y los del titular si el jugador es menor de edad).
/// </summary>
/// <param name="Role">Su rol si entrena la categoría; null si la ve por integrar la subcomisión del deporte.</param>
/// <param name="SportAgeYear">Año con el que se calcula la edad deportiva (el actual).</param>
public record CoachRosterDto(
    Guid SportId,
    string SportName,
    Guid CategoryId,
    string CategoryName,
    CategoryGender CategoryGender,
    int? MinAge,
    int? MaxAge,
    CoachRole? Role,
    int SportAgeYear,
    int ActiveCount,
    int PendingCount,
    IReadOnlyList<RosterPlayerDto> Players);

/// <param name="HasAccount">Socio con cuenta (si no, es un menor de 15 cargado por su titular).</param>
/// <param name="Email">Del propio jugador, si tiene cuenta.</param>
/// <param name="BirthDate">Null si la cuenta del jugador ya no existe.</param>
/// <param name="SportAge">Edad al 31/12 del año actual (la que usan las categorías).</param>
/// <param name="Guardian">Titular de la afiliación, si el jugador es menor de 18 y no es el titular.</param>
public record RosterPlayerDto(
    Guid MemberId,
    Guid EnrollmentId,
    long? MemberNumber,
    string FirstName,
    string LastName,
    DateOnly? BirthDate,
    int? SportAge,
    Gender? Gender,
    EnrollmentStatus Status,
    bool HasAccount,
    string? Email,
    string? PhoneNumber,
    RosterContactDto? Guardian);

public record RosterContactDto(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber);

/// <summary>
/// Lo que el repositorio sabe de cada inscripción viva de una categoría: los datos del jugador con cuenta y del titular
/// (viven en Users) los completa el servicio.
/// </summary>
public record CategoryRosterEntryDto(
    Guid EnrollmentId,
    EnrollmentStatus Status,
    Guid MemberId,
    Guid? UserId,
    long? MemberNumber,
    bool IsHolder,
    string? FirstName,
    string? LastName,
    DateOnly? BirthDate,
    Gender? Gender,
    Guid? HolderUserId);
