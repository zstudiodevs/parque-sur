using Microsoft.Extensions.Logging;
using ParqueSur.Members.Application.Exceptions;
using ParqueSur.Members.Application.Extensions;
using ParqueSur.Members.Application.Notifications;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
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
    MembershipEnricher enricher,
    MembersNotifier notifier,
    ClubClock clock) : IEnrollmentsService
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
        Guid membershipId, Guid memberId, Guid adminUserId, EnrollRequest request, CancellationToken cancellationToken)
    {
        MembershipDto? before = null;
        return Run(nameof(EnrollAsync), membershipId, async () =>
        {
            before = await GetEnriched(membershipId, cancellationToken);
            var member = before.Members.SingleOrDefault(m => m.Id == memberId)
                ?? throw new MemberNotInMembershipException(memberId);

            return await Enroll(before, member, request.CategoryId, requestedByUserId: adminUserId, approvedByUserId: adminUserId, cancellationToken);
        }, cancellationToken,
        after => MembersNotifications.EnrollmentCreated(after, NewEnrollmentId(before!, after, memberId)), actorUserId: adminUserId);
    }

    public Task<OperationResult<MembershipDto>> ApproveAsync(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken) =>
        Run(nameof(ApproveAsync), membershipId,
            () => membershipsRepository.ApproveEnrollment(membershipId, enrollmentId, adminUserId, cancellationToken), cancellationToken,
            after => MembersNotifications.EnrollmentApproved(after, enrollmentId), actorUserId: adminUserId);

    public Task<OperationResult<MembershipDto>> RejectAsync(
        Guid membershipId, Guid enrollmentId, Guid adminUserId, RejectEnrollmentRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RejectAsync), membershipId,
            () => membershipsRepository.RejectEnrollment(membershipId, enrollmentId, adminUserId, request.Reason, cancellationToken), cancellationToken,
            after => MembersNotifications.EnrollmentRejected(after, enrollmentId), actorUserId: adminUserId);

    public Task<OperationResult<MembershipDto>> EndAsync(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
        Run(nameof(EndAsync), membershipId,
            () => membershipsRepository.EndEnrollment(membershipId, enrollmentId, cancellationToken), cancellationToken,
            after => MembersNotifications.EnrollmentEnded(after, enrollmentId));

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
        }, cancellationToken,
        after => MembersNotifications.EnrollmentCategoryChanged(after, enrollmentId));

    public Task<OperationResult<MembershipDto>> BonifyAsync(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken) =>
        Run(nameof(BonifyAsync), membershipId,
            () => membershipsRepository.BonifyEnrollment(membershipId, enrollmentId, adminUserId, cancellationToken), cancellationToken,
            after => MembersNotifications.EnrollmentBonified(after, enrollmentId), actorUserId: adminUserId);

    public Task<OperationResult<MembershipDto>> RemoveBonificationAsync(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken) =>
        Run(nameof(RemoveBonificationAsync), membershipId,
            () => membershipsRepository.RemoveEnrollmentBonification(membershipId, enrollmentId, cancellationToken), cancellationToken,
            after => MembersNotifications.EnrollmentBonificationRemoved(after, enrollmentId), actorUserId: adminUserId);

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

    public async Task<OperationResult<IReadOnlyList<EnrollmentSummaryDto>>> ExportAsync(
        EnrollmentStatus? status, Guid? sportId, CancellationToken cancellationToken)
    {
        try
        {
            var rows = await membershipsRepository.ExportEnrollments(status, sportId, MembershipsService.MaxExportRows, cancellationToken);
            var enriched = await enricher.Enrich(new PagedResult<EnrollmentSummaryDto>(rows, rows.Count, 1, Math.Max(rows.Count, 1)), cancellationToken);
            return OperationResult<IReadOnlyList<EnrollmentSummaryDto>>.Success(enriched.Items);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogEnrollmentsOperationFailed(nameof(ExportAsync), sportId, ex);
            return OperationResult<IReadOnlyList<EnrollmentSummaryDto>>.Failure(ex);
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

    public async Task<OperationResult<IReadOnlyList<SportEnrollmentStatsDto>>> GetStatsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var counts = (await membershipsRepository.GetAllEnrollmentCounts(cancellationToken)).ToDictionary(c => c.CategoryId);
            var sports = await sportsCatalog.GetAllSports(cancellationToken);

            IReadOnlyList<SportEnrollmentStatsDto> stats = [.. sports
                .Select(sport =>
                {
                    // Las categorías inactivas solo aparecen si todavía tienen inscripciones vivas
                    var categories = sport.Categories
                        .Select(c =>
                        {
                            var count = counts.GetValueOrDefault(c.Id);
                            return new CategoryEnrollmentStatsDto(
                                c.Id, c.Name, c.Gender, sport.IsActive && c.IsActive, count?.ActiveCount ?? 0, count?.PendingCount ?? 0);
                        })
                        .Where(c => c.IsActive || c.ActiveCount + c.PendingCount > 0)
                        .ToList();
                    return new SportEnrollmentStatsDto(
                        sport.Id,
                        sport.Name,
                        sport.IsActive,
                        categories.Sum(c => c.ActiveCount),
                        categories.Sum(c => c.PendingCount),
                        categories);
                })
                .Where(s => s.IsActive || s.ActiveCount + s.PendingCount > 0)
                .OrderByDescending(s => s.ActiveCount)
                .ThenBy(s => s.SportName)];
            return OperationResult<IReadOnlyList<SportEnrollmentStatsDto>>.Success(stats);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogEnrollmentsOperationFailed(nameof(GetStatsAsync), null, ex);
            return OperationResult<IReadOnlyList<SportEnrollmentStatsDto>>.Failure(ex);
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
    private int SportAgeOf(MemberDto member) =>
        SportAge.For(member.BirthDate, clock.Today.Year);

    /// <summary>La inscripción del miembro que no estaba antes de la operación (la que se acaba de crear).</summary>
    private static Guid NewEnrollmentId(MembershipDto before, MembershipDto after, Guid memberId)
    {
        var existing = before.Members.Single(m => m.Id == memberId).Enrollments.Select(e => e.Id).ToHashSet();
        return after.Members.Single(m => m.Id == memberId).Enrollments.Single(e => !existing.Contains(e.Id)).Id;
    }

    /// <summary>
    /// Ejecuta la operación, completa la respuesta y traduce las excepciones a un resultado fallido. Si la operación
    /// salió bien, publica las notificaciones que arma <paramref name="notify"/> (salvo a <paramref name="actorUserId"/>).
    /// </summary>
    private async Task<OperationResult<MembershipDto>> Run(
        string operation,
        Guid? target,
        Func<Task<MembershipDto>> action,
        CancellationToken cancellationToken,
        Func<MembershipDto, IEnumerable<NewNotification>>? notify = null,
        Guid? actorUserId = null)
    {
        try
        {
            var membership = await enricher.Enrich(await action(), cancellationToken);
            if (notify is not null)
                await notifier.NotifyAsync(operation, () => notify(membership), actorUserId);
            return OperationResult<MembershipDto>.Success(membership);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogEnrollmentsOperationFailed(operation, target, ex);
            return OperationResult<MembershipDto>.Failure(ex);
        }
    }
}
