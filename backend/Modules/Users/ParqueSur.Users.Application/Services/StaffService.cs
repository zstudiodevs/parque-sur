using Microsoft.Extensions.Logging;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Application.Extensions;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Contracts.Services;

namespace ParqueSur.Users.Application.Services;

/// <summary>
/// Personal del club (roles de Identity). A diferencia del resto de Users, los errores llevan <c>ErrorType</c> y
/// <c>ErrorCode</c> (<see cref="OperationResult{T}.Failure(Exception)"/>) para que el frontend los traduzca.
/// Un rol nuevo llega al access token en el siguiente login o refresh.
/// </summary>
internal class StaffService(
    ILogger<StaffService> logger,
    IStaffRepository staffRepository) : IStaffService
{
    public async Task<OperationResult<IReadOnlyList<StaffMemberDto>>> GetStaffAsync(CancellationToken cancellationToken) =>
        OperationResult<IReadOnlyList<StaffMemberDto>>.Success(await staffRepository.GetStaff(cancellationToken));

    public async Task<OperationResult<StaffMemberDto>> AssignRoleAsync(AssignStaffRoleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var member = await staffRepository.AssignRole(request.Email ?? string.Empty, request.Role ?? string.Empty, cancellationToken);
            return OperationResult<StaffMemberDto>.Success(member);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogStaffRoleChangeFailed(ex);
            return OperationResult<StaffMemberDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<bool>> RemoveRoleAsync(Guid actorUserId, Guid userId, string role, CancellationToken cancellationToken)
    {
        try
        {
            await staffRepository.RemoveRole(actorUserId, userId, role, cancellationToken);
            return OperationResult<bool>.Success(true);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogStaffRoleChangeFailed(ex);
            return OperationResult<bool>.Failure(ex);
        }
    }
}
