using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Contracts.Services;

public interface IStaffService
{
    Task<OperationResult<IReadOnlyList<StaffMemberDto>>> GetStaffAsync(CancellationToken cancellationToken);
    Task<OperationResult<StaffMemberDto>> AssignRoleAsync(AssignStaffRoleRequest request, CancellationToken cancellationToken);
    Task<OperationResult<bool>> RemoveRoleAsync(Guid actorUserId, Guid userId, string role, CancellationToken cancellationToken);
}
