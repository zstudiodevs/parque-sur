using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Contracts.Services;

/// <summary>Inscripciones de los miembros a los deportes. Las escrituras devuelven la afiliación actualizada.</summary>
public interface IEnrollmentsService
{
    // Autogestión: el titular inscribe a cualquier miembro de su grupo; cada socio con cuenta, a sí mismo.
    // Quedan pendientes de aprobación.
    Task<OperationResult<MembershipDto>> EnrollMyMemberAsync(Guid userId, Guid memberId, EnrollRequest request, CancellationToken cancellationToken);

    /// <summary>Baja del deporte o retiro de la solicitud pendiente (mismas reglas que para inscribir).</summary>
    Task<OperationResult<MembershipDto>> EndMyEnrollmentAsync(Guid userId, Guid enrollmentId, CancellationToken cancellationToken);

    // Administración: las altas nacen activas.
    Task<OperationResult<MembershipDto>> EnrollAsync(Guid membershipId, Guid memberId, Guid adminUserId, EnrollRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> ApproveAsync(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> RejectAsync(Guid membershipId, Guid enrollmentId, Guid adminUserId, RejectEnrollmentRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> EndAsync(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> ChangeCategoryAsync(Guid membershipId, Guid enrollmentId, ChangeEnrollmentCategoryRequest request, CancellationToken cancellationToken);

    /// <summary>El club deja de cobrar (o vuelve a cobrar) el arancel del deporte. Avisa al titular.</summary>
    Task<OperationResult<MembershipDto>> BonifyAsync(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> RemoveBonificationAsync(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken);

    Task<OperationResult<PagedResult<EnrollmentSummaryDto>>> SearchAsync(
        EnrollmentStatus? status, Guid? sportId, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>Las inscripciones del listado con los mismos filtros, sin paginar, con los nombres completos.</summary>
    Task<OperationResult<IReadOnlyList<EnrollmentSummaryDto>>> ExportAsync(
        EnrollmentStatus? status, Guid? sportId, CancellationToken cancellationToken);
    Task<OperationResult<IReadOnlyList<CategoryEnrollmentCountDto>>> GetCountsAsync(Guid sportId, CancellationToken cancellationToken);

    /// <summary>Inscriptos por deporte y categoría para el panel (más inscriptos activos primero).</summary>
    Task<OperationResult<IReadOnlyList<SportEnrollmentStatsDto>>> GetStatsAsync(CancellationToken cancellationToken);
}
