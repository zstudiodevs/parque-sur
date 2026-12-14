using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.Members.Contracts.Repositories;

/// <summary>
/// Afiliaciones y sus miembros. Los <see cref="MemberDto"/> de socios con cuenta salen sin datos personales
/// (los completa el servicio desde Users). Todas las escrituras devuelven la afiliación actualizada.
/// </summary>
public interface IMembershipsRepository
{
    Task<MembershipDto> GetMembership(Guid membershipId, CancellationToken cancellationToken);

    /// <summary>La afiliación viva del usuario o, si no tiene, la última en la que fue titular; null si nunca tuvo.</summary>
    Task<MembershipDto?> GetCurrentMembershipOfUser(Guid userId, CancellationToken cancellationToken);

    /// <summary>Listado paginado de la administración, más recientes primero.</summary>
    /// <param name="users">Lo que los filtros necesitan de Users (búsqueda y género de las cuentas).</param>
    Task<PagedResult<MembershipSummaryDto>> SearchMemberships(
        MembershipSearchFilter filter,
        MembershipUserFilter users,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Las afiliaciones del listado con los mismos filtros, sin paginar (como mucho <paramref name="limit"/>).</summary>
    Task<IReadOnlyList<MembershipExportRow>> ExportMemberships(
        MembershipSearchFilter filter,
        MembershipUserFilter users,
        int limit,
        CancellationToken cancellationToken);

    Task<MembershipStatsDto> GetStats(CancellationToken cancellationToken);

    /// <summary>Ids de las afiliaciones activas (las que pagan la cuota del mes).</summary>
    Task<IReadOnlyList<Guid>> GetActiveMembershipIds(CancellationToken cancellationToken);

    /// <summary>Planes de las afiliaciones activas con su cuota vigente, e inscripciones activas por deporte.</summary>
    Task<RevenueCountsDto> GetRevenueCounts(CancellationToken cancellationToken);

    /// <summary>Afiliaciones y socios activos por plan, y los datos propios de cada socio activo.</summary>
    Task<CompositionDataDto> GetCompositionData(CancellationToken cancellationToken);

    /// <summary>Altas, bajas y aprobaciones de los últimos <paramref name="months"/> meses (el actual incluido).</summary>
    Task<TrendsDto> GetTrends(int months, int approvalWindowDays, CancellationToken cancellationToken);

    /// <summary>
    /// Menores sin cuenta activos de afiliaciones activas nacidos hasta <paramref name="bornUpTo"/> (cumplen 15 antes
    /// del límite, o ya los cumplieron), e inscripciones activas de miembros activos de afiliaciones activas.
    /// </summary>
    Task<AlertsDataDto> GetAlertsData(DateOnly bornUpTo, CancellationToken cancellationToken);

    /// <param name="approvedByUserId">Si se indica, la afiliación nace aprobada por ese Admin (y admite planes no públicos).</param>
    Task<MembershipDto> CreateMembership(
        Guid planId,
        Guid holderUserId,
        DateOnly holderBirthDate,
        Guid requestedByUserId,
        Guid? approvedByUserId,
        CancellationToken cancellationToken);

    Task<MembershipDto> Approve(Guid membershipId, Guid adminUserId, Guid? newPlanId, DateOnly holderBirthDate, CancellationToken cancellationToken);
    Task<MembershipDto> Reject(Guid membershipId, Guid adminUserId, string reason, CancellationToken cancellationToken);
    Task<MembershipDto> Withdraw(Guid membershipId, CancellationToken cancellationToken);
    Task<MembershipDto> Suspend(Guid membershipId, CancellationToken cancellationToken);
    Task<MembershipDto> Reactivate(Guid membershipId, CancellationToken cancellationToken);
    Task<MembershipDto> Cancel(Guid membershipId, CancellationToken cancellationToken);

    /// <summary>Pasa la afiliación a otro plan activo (con el mismo, no hace nada). El grupo debe cumplir sus reglas.</summary>
    Task<MembershipDto> ChangePlan(Guid membershipId, Guid planId, DateOnly holderBirthDate, CancellationToken cancellationToken);

    Task<MembershipDto> AddMemberWithAccount(Guid membershipId, Guid userId, bool addedByAdmin, CancellationToken cancellationToken);
    Task<MembershipDto> AddMinor(Guid membershipId, AddMinorRequest request, bool addedByAdmin, CancellationToken cancellationToken);
    Task<MembershipDto> ApproveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken);
    Task<MembershipDto> RejectMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken);
    Task<MembershipDto> RemoveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken);

    // --- Inscripciones a deportes ----------------------------------------------------------------
    // El género y la edad deportiva del miembro los resuelve el servicio (los de los socios con cuenta viven en Users).

    /// <param name="approvedByUserId">Si se indica (alta de un Admin), la inscripción nace activa.</param>
    Task<MembershipDto> Enroll(
        Guid membershipId,
        Guid memberId,
        EnrollmentCategoryDto category,
        Gender gender,
        int sportAge,
        Guid requestedByUserId,
        Guid? approvedByUserId,
        CancellationToken cancellationToken);

    Task<MembershipDto> ApproveEnrollment(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken);
    Task<MembershipDto> RejectEnrollment(Guid membershipId, Guid enrollmentId, Guid adminUserId, string reason, CancellationToken cancellationToken);
    Task<MembershipDto> EndEnrollment(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken);
    Task<MembershipDto> ChangeEnrollmentCategory(
        Guid membershipId, Guid enrollmentId, EnrollmentCategoryDto category, Gender gender, int sportAge, CancellationToken cancellationToken);
    Task<MembershipDto> BonifyEnrollment(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken);
    Task<MembershipDto> RemoveEnrollmentBonification(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken);

    /// <summary>Más recientes primero. Nombres de socios con cuenta, deportes y categorías: los completa el servicio.</summary>
    Task<PagedResult<EnrollmentSummaryDto>> SearchEnrollments(
        EnrollmentStatus? status, Guid? sportId, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>Las inscripciones del listado con los mismos filtros, sin paginar (como mucho <paramref name="limit"/>).</summary>
    Task<IReadOnlyList<EnrollmentSummaryDto>> ExportEnrollments(
        EnrollmentStatus? status, Guid? sportId, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<CategoryEnrollmentCountDto>> GetEnrollmentCounts(Guid sportId, CancellationToken cancellationToken);

    /// <summary>Inscriptos vivos por categoría de todos los deportes (mismo conteo que <see cref="GetEnrollmentCounts"/>).</summary>
    Task<IReadOnlyList<SportCategoryEnrollmentCountDto>> GetAllEnrollmentCounts(CancellationToken cancellationToken);

    /// <summary>
    /// Inscripciones vivas (activas y pendientes, no las suspendidas: mismo criterio que los conteos) de la categoría,
    /// con el miembro y el titular de su afiliación.
    /// </summary>
    Task<IReadOnlyList<CategoryRosterEntryDto>> GetCategoryRoster(Guid categoryId, CancellationToken cancellationToken);
}
