using Microsoft.Extensions.Logging;
using ParqueSur.Members.Application.Exceptions;
using ParqueSur.Members.Application.Extensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Members.Application.Services;

/// <summary>
/// Casos de uso de afiliaciones. Resuelve los usuarios en Users (<see cref="IUserDirectory"/>), delega las reglas
/// en el repositorio/dominio y completa los datos personales de los socios con cuenta en las respuestas.
/// </summary>
internal class MembershipsService(
    ILogger<MembershipsService> logger,
    IMembershipsRepository membershipsRepository,
    IUserDirectory userDirectory) : IMembershipsService
{
    /// <summary>Máximo de usuarios que se buscan por nombre/email en el listado de administración.</summary>
    private const int SearchUserLimit = 200;

    // --- Autogestión -------------------------------------------------------------------------------

    public Task<OperationResult<MembershipDto>> GetMyMembershipAsync(Guid userId, CancellationToken cancellationToken) =>
        Run(nameof(GetMyMembershipAsync), userId, async () =>
            await membershipsRepository.GetCurrentMembershipOfUser(userId, cancellationToken)
                ?? throw new NoMembershipException(userId),
            cancellationToken);

    public Task<OperationResult<MembershipDto>> RequestMembershipAsync(Guid userId, RequestMembershipRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RequestMembershipAsync), userId, async () =>
        {
            var user = await RequireUser(userId, cancellationToken);
            return await membershipsRepository.CreateMembership(
                request.PlanId, user.Id, user.BirthDate, requestedByUserId: userId, approvedByUserId: null, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> WithdrawMyMembershipAsync(Guid userId, CancellationToken cancellationToken) =>
        Run(nameof(WithdrawMyMembershipAsync), userId, async () =>
        {
            var membership = await RequireHeldMembership(userId, cancellationToken);
            return await membershipsRepository.Withdraw(membership.Id, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> AddMyMemberWithAccountAsync(Guid userId, AddMemberWithAccountRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddMyMemberWithAccountAsync), userId, async () =>
        {
            var membership = await RequireHeldMembership(userId, cancellationToken);
            var user = await RequireUserByEmail(request.Email, cancellationToken);
            return await membershipsRepository.AddMemberWithAccount(membership.Id, user.Id, addedByAdmin: false, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> AddMyMinorAsync(Guid userId, AddMinorRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddMyMinorAsync), userId, async () =>
        {
            var membership = await RequireHeldMembership(userId, cancellationToken);
            return await membershipsRepository.AddMinor(membership.Id, request, addedByAdmin: false, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> RemoveMyMemberAsync(Guid userId, Guid memberId, CancellationToken cancellationToken) =>
        Run(nameof(RemoveMyMemberAsync), userId, async () =>
        {
            var membership = await RequireHeldMembership(userId, cancellationToken);
            return await membershipsRepository.RemoveMember(membership.Id, memberId, cancellationToken);
        }, cancellationToken);

    // --- Administración ----------------------------------------------------------------------------

    public async Task<OperationResult<PagedResult<MembershipSummaryDto>>> SearchAsync(
        MembershipStatus? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        try
        {
            var userIds = string.IsNullOrWhiteSpace(search)
                ? null
                : await userDirectory.SearchIds(search, SearchUserLimit, cancellationToken);
            var result = await membershipsRepository.SearchMemberships(status, userIds, search, page, pageSize, cancellationToken);

            var holders = await UsersById(result.Items.Select(i => i.HolderUserId), cancellationToken);
            var items = result.Items
                .Select(item => holders.TryGetValue(item.HolderUserId, out var holder)
                    ? item with { HolderName = $"{holder.FirstName} {holder.LastName}", HolderEmail = holder.Email }
                    : item)
                .ToList();
            return OperationResult<PagedResult<MembershipSummaryDto>>.Success(result with { Items = items });
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(nameof(SearchAsync), null, ex);
            return OperationResult<PagedResult<MembershipSummaryDto>>.Failure(ex);
        }
    }

    public Task<OperationResult<MembershipDto>> GetAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(GetAsync), membershipId, () => membershipsRepository.GetMembership(membershipId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> CreateAsync(Guid adminUserId, CreateMembershipRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CreateAsync), null, async () =>
        {
            var user = await RequireUserByEmail(request.Email, cancellationToken);
            return await membershipsRepository.CreateMembership(
                request.PlanId, user.Id, user.BirthDate, requestedByUserId: adminUserId, approvedByUserId: adminUserId, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> ApproveAsync(Guid membershipId, Guid adminUserId, ApproveMembershipRequest request, CancellationToken cancellationToken) =>
        Run(nameof(ApproveAsync), membershipId, async () =>
        {
            // La edad del titular (vive en Users) decide si el grupo puede pasar a un plan familiar
            var membership = await membershipsRepository.GetMembership(membershipId, cancellationToken);
            var holder = await RequireUser(HolderUserId(membership), cancellationToken);
            return await membershipsRepository.Approve(membershipId, adminUserId, request.PlanId, holder.BirthDate, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> RejectAsync(Guid membershipId, Guid adminUserId, RejectMembershipRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RejectAsync), membershipId, () => membershipsRepository.Reject(membershipId, adminUserId, request.Reason, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> SuspendAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(SuspendAsync), membershipId, () => membershipsRepository.Suspend(membershipId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> ReactivateAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(ReactivateAsync), membershipId, () => membershipsRepository.Reactivate(membershipId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> CancelAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(CancelAsync), membershipId, () => membershipsRepository.Cancel(membershipId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> AddMemberWithAccountAsync(Guid membershipId, AddMemberWithAccountRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddMemberWithAccountAsync), membershipId, async () =>
        {
            var user = await RequireUserByEmail(request.Email, cancellationToken);
            return await membershipsRepository.AddMemberWithAccount(membershipId, user.Id, addedByAdmin: true, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> AddMinorAsync(Guid membershipId, AddMinorRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddMinorAsync), membershipId, () => membershipsRepository.AddMinor(membershipId, request, addedByAdmin: true, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> ApproveMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Run(nameof(ApproveMemberAsync), membershipId, () => membershipsRepository.ApproveMember(membershipId, memberId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> RejectMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Run(nameof(RejectMemberAsync), membershipId, () => membershipsRepository.RejectMember(membershipId, memberId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> RemoveMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Run(nameof(RemoveMemberAsync), membershipId, () => membershipsRepository.RemoveMember(membershipId, memberId, cancellationToken), cancellationToken);

    // --- Ayudas ------------------------------------------------------------------------------------

    /// <summary>La afiliación actual del usuario, que debe ser su titular (solo el titular la gestiona).</summary>
    private async Task<MembershipDto> RequireHeldMembership(Guid userId, CancellationToken cancellationToken)
    {
        var membership = await membershipsRepository.GetCurrentMembershipOfUser(userId, cancellationToken)
            ?? throw new NoMembershipException(userId);
        if (HolderUserId(membership) != userId)
            throw new NotMembershipHolderException(userId);
        return membership;
    }

    private async Task<UserSummaryDto> RequireUser(Guid userId, CancellationToken cancellationToken) =>
        await userDirectory.GetById(userId, cancellationToken) ?? throw new UserAccountNotFoundException(userId);

    private async Task<UserSummaryDto> RequireUserByEmail(string email, CancellationToken cancellationToken) =>
        await userDirectory.FindByEmail(email ?? string.Empty, cancellationToken) ?? throw new MemberUserNotFoundException(email ?? string.Empty);

    private static Guid HolderUserId(MembershipDto membership) =>
        membership.Members.Single(m => m.IsHolder).UserId!.Value;

    private async Task<Dictionary<Guid, UserSummaryDto>> UsersById(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var users = await userDirectory.GetByIds(userIds, cancellationToken);
        return users.ToDictionary(u => u.Id);
    }

    /// <summary>Completa nombre, email, nacimiento y género de los socios con cuenta (viven en Users).</summary>
    private async Task<MembershipDto> WithUserData(MembershipDto membership, CancellationToken cancellationToken)
    {
        var users = await UsersById(membership.Members.Where(m => m.UserId is not null).Select(m => m.UserId!.Value), cancellationToken);
        var members = membership.Members
            .Select(m => m.UserId is { } id && users.TryGetValue(id, out var user)
                ? m with
                {
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    BirthDate = user.BirthDate,
                    Gender = user.Gender,
                }
                : m)
            .ToList();
        return membership with { Members = members };
    }

    /// <summary>Ejecuta la operación, completa los datos de los socios y traduce las excepciones a un resultado fallido.</summary>
    private async Task<OperationResult<MembershipDto>> Run(
        string operation, Guid? target, Func<Task<MembershipDto>> action, CancellationToken cancellationToken)
    {
        try
        {
            var membership = await action();
            return OperationResult<MembershipDto>.Success(await WithUserData(membership, cancellationToken));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(operation, target, ex);
            return OperationResult<MembershipDto>.Failure(ex);
        }
    }
}
