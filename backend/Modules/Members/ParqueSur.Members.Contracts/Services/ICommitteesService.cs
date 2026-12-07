using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Contracts.Services;

/// <summary>Subcomisiones de los deportes: su panel y la gestión de sus integrantes (Admin y Secretaría).</summary>
public interface ICommitteesService
{
    Task<OperationResult<CommitteeDashboardDto>> GetMyDashboardAsync(Guid userId, CancellationToken cancellationToken);
    Task<OperationResult<IReadOnlyList<CommitteeAssignmentDto>>> SearchAsync(Guid? sportId, bool includeEnded, CancellationToken cancellationToken);
    Task<OperationResult<CommitteeAssignmentDto>> AssignAsync(AssignCommitteeRequest request, CancellationToken cancellationToken);
    Task<OperationResult<bool>> EndAsync(Guid assignmentId, CancellationToken cancellationToken);
}
