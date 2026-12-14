using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <summary>
/// Inscripción de un miembro a un deporte. Los nombres del deporte y la categoría vienen de Sports: el repositorio los
/// deja vacíos y el servicio los completa.
/// </summary>
/// <param name="IsBonified">El club no cobra el arancel del deporte.</param>
public record EnrollmentDto(
    Guid Id,
    Guid MemberId,
    Guid SportId,
    string SportName,
    Guid CategoryId,
    string CategoryName,
    CategoryGender CategoryGender,
    EnrollmentStatus Status,
    DateTime RequestedAt,
    DateTime? ReviewedAt,
    string? RejectionReason,
    DateTime? EndedAt,
    bool IsBonified = false);

/// <summary>
/// Fila del listado de inscripciones. Nombre del socio (si tiene cuenta) y de deporte y categoría los completa el servicio.
/// </summary>
public record EnrollmentSummaryDto(
    Guid Id,
    Guid MembershipId,
    Guid MemberId,
    Guid? UserId,
    long? MemberNumber,
    string MemberName,
    Guid SportId,
    string SportName,
    Guid CategoryId,
    string CategoryName,
    EnrollmentStatus Status,
    DateTime RequestedAt,
    bool IsBonified = false);

/// <summary>Inscriptos por categoría de un deporte (vivos: activos y pendientes).</summary>
public record CategoryEnrollmentCountDto(
    Guid CategoryId,
    int ActiveCount,
    int PendingCount);

public record EnrollRequest(Guid CategoryId);

public record ChangeEnrollmentCategoryRequest(Guid CategoryId);

public record RejectEnrollmentRequest(string Reason);

/// <summary>Inscriptos vivos (activos y pendientes) de una categoría, con su deporte.</summary>
public record SportCategoryEnrollmentCountDto(Guid SportId, Guid CategoryId, int ActiveCount, int PendingCount);

/// <summary>
/// Inscriptos de un deporte para el panel de administración: los deportes activos (y los inactivos que aún tienen
/// inscripciones vivas), con sus categorías activas (y las inactivas con inscripciones). Los conteos son los mismos
/// que <see cref="CategoryEnrollmentCountDto"/>.
/// </summary>
public record SportEnrollmentStatsDto(
    Guid SportId,
    string SportName,
    bool IsActive,
    int ActiveCount,
    int PendingCount,
    IReadOnlyList<CategoryEnrollmentStatsDto> Categories);

public record CategoryEnrollmentStatsDto(
    Guid CategoryId,
    string Name,
    CategoryGender Gender,
    bool IsActive,
    int ActiveCount,
    int PendingCount);
