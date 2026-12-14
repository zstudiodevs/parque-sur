using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Contracts.Services;

public interface IMembershipsService
{
    // Autogestión: el usuario sobre su propia afiliación. Las altas quedan pendientes y solo el titular la gestiona.
    Task<OperationResult<MembershipDto>> GetMyMembershipAsync(Guid userId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> RequestMembershipAsync(Guid userId, RequestMembershipRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> WithdrawMyMembershipAsync(Guid userId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> AddMyMemberWithAccountAsync(Guid userId, AddMemberWithAccountRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> AddMyMinorAsync(Guid userId, AddMinorRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> RemoveMyMemberAsync(Guid userId, Guid memberId, CancellationToken cancellationToken);

    // Administración: lo que da de alta un Admin nace aprobado.
    Task<OperationResult<MembershipStatsDto>> GetStatsAsync(CancellationToken cancellationToken);
    Task<OperationResult<RevenueStatsDto>> GetRevenueAsync(CancellationToken cancellationToken);
    Task<OperationResult<CompositionStatsDto>> GetCompositionAsync(CancellationToken cancellationToken);
    Task<OperationResult<AlertsDto>> GetAlertsAsync(CancellationToken cancellationToken);
    Task<OperationResult<TrendsDto>> GetTrendsAsync(int months, CancellationToken cancellationToken);
    Task<OperationResult<PagedResult<MembershipSummaryDto>>> SearchAsync(
        MembershipSearchFilter filter, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>Las afiliaciones del listado con los mismos filtros, sin paginar, con los datos de cada miembro.</summary>
    Task<OperationResult<IReadOnlyList<MembershipExportRow>>> ExportAsync(MembershipSearchFilter filter, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> GetAsync(Guid membershipId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> CreateAsync(Guid adminUserId, CreateMembershipRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> ApproveAsync(Guid membershipId, Guid adminUserId, ApproveMembershipRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> RejectAsync(Guid membershipId, Guid adminUserId, RejectMembershipRequest request, CancellationToken cancellationToken);

    /// <summary>Cambia el plan de una afiliación (p. ej. a uno bonificado). Si cambió, avisa al titular.</summary>
    Task<OperationResult<MembershipDto>> ChangePlanAsync(Guid membershipId, Guid adminUserId, ChangePlanRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> SuspendAsync(Guid membershipId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> ReactivateAsync(Guid membershipId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> CancelAsync(Guid membershipId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> AddMemberWithAccountAsync(Guid membershipId, AddMemberWithAccountRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> AddMinorAsync(Guid membershipId, AddMinorRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> ApproveMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> RejectMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken);
    Task<OperationResult<MembershipDto>> RemoveMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken);
}
