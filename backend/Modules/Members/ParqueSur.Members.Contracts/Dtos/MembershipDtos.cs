using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <param name="CurrentFee">Cuota social vigente hoy (la del plan), o null si el plan no tiene.</param>
/// <param name="SportFees">Arancel vigente de cada inscripción activa (lo completa el servicio desde Sports).</param>
/// <param name="MonthlyTotal">Cuota social + aranceles de las inscripciones activas.</param>
public record MembershipDto(
    Guid Id,
    MembershipStatus Status,
    MembershipPlanInfoDto Plan,
    PlanFeeDto? CurrentFee,
    DateTime RequestedAt,
    DateTime? ReviewedAt,
    string? RejectionReason,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<EnrollmentFeeDto> SportFees,
    decimal MonthlyTotal);

/// <param name="Amount">Arancel vigente del deporte, o null si no tiene.</param>
public record EnrollmentFeeDto(
    Guid EnrollmentId,
    Guid MemberId,
    Guid SportId,
    string SportName,
    decimal? Amount);

public record MembershipPlanInfoDto(
    Guid Id,
    string Name,
    PlanKind Kind);

/// <summary>
/// Miembro de una afiliación. Para los socios con cuenta (<see cref="UserId"/>) los datos personales vienen de Users:
/// el repositorio los deja vacíos y el servicio los completa.
/// </summary>
public record MemberDto(
    Guid Id,
    Guid? UserId,
    long? MemberNumber,
    MemberStatus Status,
    bool IsHolder,
    string FirstName,
    string LastName,
    string? Email,
    DateOnly BirthDate,
    Gender Gender,
    DateTime JoinedAt,
    IReadOnlyList<EnrollmentDto> Enrollments);

/// <summary>Fila del listado de afiliaciones. Nombre y email del titular los completa el servicio desde Users.</summary>
public record MembershipSummaryDto(
    Guid Id,
    MembershipStatus Status,
    string PlanName,
    PlanKind PlanKind,
    Guid HolderUserId,
    string HolderName,
    string HolderEmail,
    int MemberCount,
    int PendingMemberCount,
    int PendingEnrollmentCount,
    DateTime RequestedAt);

/// <summary>Solicitud de afiliación del propio usuario (queda pendiente).</summary>
public record RequestMembershipRequest(Guid PlanId);

/// <summary>Alta en ventanilla por un Admin para el usuario con ese email (nace aprobada).</summary>
public record CreateMembershipRequest(string Email, Guid PlanId);

/// <param name="PlanId">Plan con el que se aprueba, si cambia respecto del solicitado.</param>
public record ApproveMembershipRequest(Guid? PlanId);

public record RejectMembershipRequest(string Reason);

/// <summary>Socio con cuenta: se identifica por el email de su cuenta.</summary>
public record AddMemberWithAccountRequest(string Email);

/// <summary>Menor de 15 sin cuenta.</summary>
public record AddMinorRequest(
    string FirstName,
    string LastName,
    DateOnly BirthDate,
    Gender Gender);

/// <summary>
/// Cifras del club para el panel de administración. Socios activos = miembros activos de afiliaciones activas
/// (no cuenta las suspendidas); afiliaciones activas = grupos (titular + miembros) activos.
/// </summary>
/// <param name="PendingMembers">
/// Miembros pendientes de afiliaciones activas (los de una afiliación pendiente se aprueban con ella).
/// </param>
public record MembershipStatsDto(
    int ActiveMembers,
    int ActiveMemberships,
    int SuspendedMemberships,
    int PendingMemberships,
    int PendingMembers,
    int PendingEnrollments);
