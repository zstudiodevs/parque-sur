using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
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

    /// <param name="userIds">Usuarios cuyo nombre/email coincide con la búsqueda (resueltos en Users).</param>
    /// <param name="search">Texto a buscar en el nombre de los menores sin cuenta.</param>
    Task<PagedResult<MembershipSummaryDto>> SearchMemberships(
        MembershipStatus? status,
        IReadOnlyCollection<Guid>? userIds,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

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

    Task<MembershipDto> AddMemberWithAccount(Guid membershipId, Guid userId, bool addedByAdmin, CancellationToken cancellationToken);
    Task<MembershipDto> AddMinor(Guid membershipId, AddMinorRequest request, bool addedByAdmin, CancellationToken cancellationToken);
    Task<MembershipDto> ApproveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken);
    Task<MembershipDto> RejectMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken);
    Task<MembershipDto> RemoveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken);
}
