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
using ParqueSur.Sports.Contracts;
using ParqueSur.Sports.Contracts.Catalog;

namespace ParqueSur.Members.Application.Services;

/// <summary>
/// Casos de uso de inscripciones. Resuelve la categoría en Sports (<see cref="ISportsCatalog"/>) y el género y la
/// edad deportiva del miembro (de Users o de los datos del menor), y delega las reglas en el repositorio/dominio.
/// </summary>
internal class EnrollmentsService(
    ILogger<EnrollmentsService> logger,
    IMembershipsRepository membershipsRepository,
    ISportsCatalog sportsCatalog,
    MembershipEnricher enricher) : IEnrollmentsService
{
    // --- Autogestión -------------------------------------------------------------------------------

    public Task<OperationResult<MembershipDto>> EnrollMyMemberAsync(Guid userId, Guid memberId, EnrollRequest request, CancellationToken cancellationToken) =>
        Run(nameof(EnrollMyMemberAsync), userId, async () =>
        {
            var membership = await RequireOwnMembership(userId, cancellationToken);
            var member = membership.Members.SingleOrDefault(m => m.Id == memberId)
                ?? throw new MemberNotInMembershipException(memberId);
            EnsureCanManage(userId, membership, member);

            return await Enroll(membership, member, request.CategoryId, requestedByUserId: userId, approvedByUserId: null, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> EndMyEnrollmentAsync(Guid userId, Guid enrollmentId, CancellationToken cancellationToken) =>
        Run(nameof(EndMyEnrollmentAsync), userId, async () =>
        {
            var membership = await RequireOwnMembership(userId, cancellationToken);
            var member = membership.Members.SingleOrDefault(m => m.Enrollments.Any(e => e.Id == enrollmentId))
                ?? throw new MemberNotInMembershipException(enrollmentId);
            EnsureCanManage(userId, membership, member);

            return await membershipsRepository.EndEnrollment(membership.Id, enrollmentId, cancellationToken);
        }, cancellationToken);

    // --- Administración ----------------------------------------------------------------------------

    public Task<OperationResult<MembershipDto>> EnrollAsync(
        Guid membershipId, Guid memberId, Guid adminUserId, EnrollRequest request, CancellationToken cancellationToken) =>
        Run(nameof(EnrollAsync), membershipId, async () =>
        {
            var membership = await GetEnriched(membershipId, cancellationToken);
            var member = membership.Members.SingleOrDefault(m => m.Id == memberId)
                ?? throw new MemberNotInMembershipException(memberId);

            return await Enroll(membership, member, request.CategoryId, requestedByUserId: adminUserId, approvedByUserId: adminUserId, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> ApproveAsync(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken) =>
        Run(nameof(ApproveAsync), membershipId,
            () => membershipsRepository.ApproveEnrollment(membershipId, enrollmentId, adminUserId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> RejectAsync(
        Guid membershipId, Guid enrollmentId, Guid adminUserId, RejectEnrollmentRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RejectAsync), membershipId,
            () => membershipsRepository.RejectEnrollment(membershipId, enrollmentId, adminUserId, request.Reason, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> EndAsync(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
        Run(nameof(EndAsync), membershipId,
            () => membershipsRepository.EndEnrollment(membershipId, enrollmentId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> ChangeCategoryAsync(
        Guid membershipId, Guid enrollmentId, ChangeEnrollmentCategoryRequest request, CancellationToken cancellationToken) =>
        Run(nameof(ChangeCategoryAsync), membershipId, async () =>
        {
            var membership = await GetEnriched(membershipId, cancellationToken);
            var member = membership.Members.SingleOrDefault(m => m.Enrollments.Any(e => e.Id == enrollmentId))
                ?? throw new MemberNotInMembershipException(enrollmentId);
            var category = await RequireCategory(request.CategoryId, cancellationToken);

            return await membershipsRepository.ChangeEnrollmentCategory(
                membershipId, enrollmentId, category, member.Gender, SportAgeOf(member), cancellationToken);
        }, cancellationToken);

    public async Task<OperationResult<PagedResult<EnrollmentSummaryDto>>> SearchAsync(
        EnrollmentStatus? status, Guid? sportId, int page, int pageSize, CancellationToken cancellationToken)
    {
        try
        {
            var result = await membershipsRepository.SearchEnrollments(status, sportId, page, pageSize, cancellationToken);
            return OperationResult<PagedResult<EnrollmentSummaryDto>>.Success(await enricher.Enrich(result, cancellationToken));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogEnrollmentsOperationFailed(nameof(SearchAsync), sportId, ex);
            return OperationResult<PagedResult<EnrollmentSummaryDto>>.Failure(ex);
        }
    }

    public async Task<OperationResult<IReadOnlyList<CategoryEnrollmentCountDto>>> GetCountsAsync(Guid sportId, CancellationToken cancellationToken)
    {
        try
        {
            return OperationResult<IReadOnlyList<CategoryEnrollmentCountDto>>.Success(
                await membershipsRepository.GetEnrollmentCounts(sportId, cancellationToken));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogEnrollmentsOperationFailed(nameof(GetCountsAsync), sportId, ex);
            return OperationResult<IReadOnlyList<CategoryEnrollmentCountDto>>.Failure(ex);
        }
    }

    // --- Ayudas ------------------------------------------------------------------------------------

    private async Task<MembershipDto> Enroll(
        MembershipDto membership, MemberDto member, Guid categoryId, Guid requestedByUserId, Guid? approvedByUserId, CancellationToken cancellationToken)
    {
        var category = await RequireCategory(categoryId, cancellationToken);
        return await membershipsRepository.Enroll(
            membership.Id, member.Id, category, member.Gender, SportAgeOf(member), requestedByUserId, approvedByUserId, cancellationToken);
    }

    /// <summary>La afiliación actual del usuario, con los datos personales de sus miembros ya completos.</summary>
    private async Task<MembershipDto> RequireOwnMembership(Guid userId, CancellationToken cancellationToken)
    {
        var membership = await membershipsRepository.GetCurrentMembershipOfUser(userId, cancellationToken)
            ?? throw new NoMembershipException(userId);
        return await enricher.Enrich(membership, cancellationToken);
    }

    private async Task<MembershipDto> GetEnriched(Guid membershipId, CancellationToken cancellationToken) =>
        await enricher.Enrich(await membershipsRepository.GetMembership(membershipId, cancellationToken), cancellationToken);

    /// <summary>El titular gestiona a cualquier miembro de su grupo; los demás socios con cuenta, solo a sí mismos.</summary>
    private static void EnsureCanManage(Guid userId, MembershipDto membership, MemberDto member)
    {
        var isHolder = membership.Members.Any(m => m.IsHolder && m.UserId == userId);
        if (!isHolder && member.UserId != userId)
            throw new CannotManageMemberException(member.Id);
    }

    private async Task<EnrollmentCategoryDto> RequireCategory(Guid categoryId, CancellationToken cancellationToken)
    {
        var category = (await sportsCatalog.GetCategories([categoryId], cancellationToken)).SingleOrDefault()
            ?? throw new EnrollmentCategoryNotFoundException(categoryId);
        return new EnrollmentCategoryDto(
            category.Id, category.SportId, category.Gender, category.MinAge, category.MaxAge, category.IsAvailable);
    }

    /// <summary>Edad deportiva de este año (edad al 31/12), la que usan las categorías.</summary>
    private static int SportAgeOf(MemberDto member) =>
        SportAge.For(member.BirthDate, DateTime.UtcNow.Year);

    /// <summary>Ejecuta la operación, completa la respuesta y traduce las excepciones a un resultado fallido.</summary>
    private async Task<OperationResult<MembershipDto>> Run(
        string operation, Guid? target, Func<Task<MembershipDto>> action, CancellationToken cancellationToken)
    {
        try
        {
            var membership = await action();
            return OperationResult<MembershipDto>.Success(await enricher.Enrich(membership, cancellationToken));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogEnrollmentsOperationFailed(operation, target, ex);
            return OperationResult<MembershipDto>.Failure(ex);
        }
    }
}
