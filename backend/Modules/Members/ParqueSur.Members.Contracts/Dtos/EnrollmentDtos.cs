using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <summary>
/// Inscripción de un miembro a un deporte. Los nombres del deporte y la categoría vienen de Sports: el repositorio los
/// deja vacíos y el servicio los completa.
/// </summary>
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
    DateTime? EndedAt);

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
    DateTime RequestedAt);

/// <summary>Inscriptos por categoría de un deporte (vivos: activos y pendientes).</summary>
public record CategoryEnrollmentCountDto(
    Guid CategoryId,
    int ActiveCount,
    int PendingCount);

public record EnrollRequest(Guid CategoryId);

public record ChangeEnrollmentCategoryRequest(Guid CategoryId);

public record RejectEnrollmentRequest(string Reason);
