using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <param name="CurrentFee">
/// Cuota social vigente hoy (la del plan), o null si el plan no tiene. Si el plan es bonificado es informativa: no suma.
/// </param>
/// <param name="SportFees">
/// Arancel vigente de cada inscripción activa (lo completa el servicio desde Sports), también de las bonificadas.
/// </param>
/// <param name="MonthlyTotal">
/// Lo que se cobra por mes: la cuota social (salvo que el plan sea bonificado) + los aranceles de las inscripciones
/// activas no bonificadas.
/// </param>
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
/// <param name="IsBonified">El club no lo cobra: no suma al total.</param>
public record EnrollmentFeeDto(
    Guid EnrollmentId,
    Guid MemberId,
    Guid SportId,
    string SportName,
    decimal? Amount,
    bool IsBonified = false);

/// <param name="IsBonified">La cuota social no se cobra (es informativa).</param>
public record MembershipPlanInfoDto(
    Guid Id,
    string Name,
    PlanKind Kind,
    bool IsBonified = false);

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

/// <summary>Cambio de plan de una afiliación (p. ej. a uno bonificado): el grupo debe cumplir las reglas del plan nuevo.</summary>
public record ChangePlanRequest(Guid PlanId);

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

/// <summary>
/// Ingreso mensual estimado de las afiliaciones activas con las cuotas vigentes hoy: la suma de sus
/// <see cref="MembershipDto.MonthlyTotal"/> (cuota social del plan + arancel de cada inscripción activa, sin lo
/// bonificado). No refleja pagos.
/// </summary>
public record RevenueStatsDto(
    decimal PlanFees,
    decimal SportFees,
    decimal Total,
    IReadOnlyList<RevenueLineDto> ByPlan,
    IReadOnlyList<RevenueLineDto> BySport);

/// <param name="Count">Afiliaciones activas del plan o inscripciones activas del deporte.</param>
/// <param name="UnitFee">Cuota o arancel vigente; null si no tiene (suma 0).</param>
/// <param name="Subtotal">(<paramref name="Count"/> − <paramref name="Bonified"/>) × <paramref name="UnitFee"/>.</param>
/// <param name="Bonified">
/// Cuántas no pagan: todas las afiliaciones de un plan bonificado, o las inscripciones bonificadas del deporte.
/// </param>
public record RevenueLineDto(Guid Id, string Name, int Count, decimal? UnitFee, decimal Subtotal, int Bonified = 0);

/// <summary>
/// Lo que el repositorio sabe del ingreso: las líneas de los planes (sus cuotas viven en Members) y cuántas
/// inscripciones activas hay por deporte (los aranceles viven en Sports y los aplica el servicio).
/// </summary>
public record RevenueCountsDto(IReadOnlyList<RevenueLineDto> ByPlan, IReadOnlyList<SportCountDto> ActiveEnrollmentsBySport);

/// <param name="Bonified">Cuántas de las <paramref name="Count"/> están bonificadas.</param>
public record SportCountDto(Guid SportId, int Count, int Bonified = 0);

/// <summary>
/// Composición del club para el panel: socios activos (miembros activos de afiliaciones activas) por plan, género y
/// franja de edad real. Los datos de los socios con cuenta vienen de Users; si falta alguno, cuenta como "Unknown".
/// </summary>
/// <param name="ByGender">Claves <c>Female</c>, <c>Male</c> y, si hay, <c>Unknown</c>.</param>
/// <param name="ByAgeRange">Claves <c>0-10</c>, <c>11-14</c>, <c>15-17</c>, <c>18-29</c>, <c>30-49</c>, <c>50+</c> (siempre, en ese orden) y, si hay, <c>Unknown</c>.</param>
public record CompositionStatsDto(
    int ActiveMembers,
    int MinorsWithoutAccount,
    IReadOnlyList<PlanCompositionDto> ByPlan,
    IReadOnlyList<CountByKeyDto> ByGender,
    IReadOnlyList<CountByKeyDto> ByAgeRange);

/// <summary>Afiliaciones activas de un plan y sus socios activos.</summary>
public record PlanCompositionDto(Guid PlanId, string Name, PlanKind Kind, int Memberships, int Members);

public record CountByKeyDto(string Key, int Count);

/// <summary>Lo que el repositorio sabe de la composición: planes y los datos propios de cada socio activo.</summary>
public record CompositionDataDto(IReadOnlyList<PlanCompositionDto> ByPlan, IReadOnlyList<ActiveMemberDataDto> Members);

/// <param name="BirthDate">Solo de los menores sin cuenta (los de los socios con cuenta viven en Users).</param>
public record ActiveMemberDataDto(Guid? UserId, DateOnly? BirthDate, Gender? Gender);

/// <summary>
/// Avisos del panel de administración (listas cortas; los totales dicen cuántos hay en realidad).
/// </summary>
/// <param name="TurningFifteen">
/// Menores sin cuenta (miembros activos de afiliaciones activas) que cumplen 15 en los próximos días o que ya los
/// cumplieron y siguen sin cuenta: tienen que registrarse para vincularla. Por fecha, los más urgentes primero.
/// </param>
/// <param name="CategoryYear">Año para el que se calcula la edad deportiva (el siguiente).</param>
/// <param name="CategoryMismatches">
/// Inscripciones activas cuya categoría no admite la edad deportiva del socio en <paramref name="CategoryYear"/>.
/// </param>
public record AlertsDto(
    IReadOnlyList<TurningFifteenAlertDto> TurningFifteen,
    int TurningFifteenTotal,
    int CategoryYear,
    IReadOnlyList<CategoryAgeAlertDto> CategoryMismatches,
    int CategoryMismatchTotal);

public record TurningFifteenAlertDto(
    Guid MemberId,
    Guid MembershipId,
    string FirstName,
    string LastName,
    DateOnly TurnsFifteenOn,
    string? HolderName,
    string? HolderEmail);

public record CategoryAgeAlertDto(
    Guid EnrollmentId,
    Guid MembershipId,
    Guid MemberId,
    string FirstName,
    string LastName,
    string SportName,
    string CategoryName,
    int? MinAge,
    int? MaxAge,
    int NextSportAge);

/// <summary>Lo que el repositorio sabe para los avisos (los datos de los socios con cuenta viven en Users).</summary>
public record AlertsDataDto(IReadOnlyList<MinorAlertDataDto> Minors, IReadOnlyList<EnrollmentAlertDataDto> ActiveEnrollments);

public record MinorAlertDataDto(
    Guid MemberId, Guid MembershipId, string FirstName, string LastName, DateOnly BirthDate, Guid? HolderUserId);

/// <param name="FirstName">Solo de los menores sin cuenta (igual que los otros datos personales).</param>
public record EnrollmentAlertDataDto(
    Guid EnrollmentId,
    Guid MembershipId,
    Guid MemberId,
    Guid? UserId,
    string? FirstName,
    string? LastName,
    DateOnly? BirthDate,
    Guid CategoryId);

/// <summary>
/// Evolución del club por mes (UTC), del más antiguo al actual (incluido, aunque esté en curso). Los datos anteriores
/// a la migración AddLifecycleDates son aproximados.
/// </summary>
/// <param name="AverageMembershipApprovalHours">
/// Tiempo medio entre la solicitud y la aprobación de las afiliaciones pedidas por los socios (no las altas de un
/// Admin) aprobadas en los últimos <paramref name="ApprovalWindowDays"/> días; null si no hubo.
/// </param>
public record TrendsDto(
    IReadOnlyList<MonthTrendDto> Months,
    double? AverageMembershipApprovalHours,
    double? AverageEnrollmentApprovalHours,
    int ApprovalWindowDays);

/// <param name="Month">yyyy-MM</param>
/// <param name="NewMembers">Socios aprobados en el mes.</param>
/// <param name="LeftMembers">Socios (que llegaron a estar aprobados) que dejaron el club en el mes.</param>
/// <param name="NewMemberships">Afiliaciones aprobadas en el mes.</param>
/// <param name="NewEnrollments">Inscripciones a deportes aprobadas en el mes.</param>
public record MonthTrendDto(string Month, int NewMembers, int LeftMembers, int NewMemberships, int NewEnrollments);
