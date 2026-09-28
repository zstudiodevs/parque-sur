using Microsoft.Extensions.Logging;
using ParqueSur.Members.Application.Exceptions;
using ParqueSur.Members.Application.Extensions;
using ParqueSur.Members.Application.Notifications;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Members.Application.Services;

internal class CoachesService(
    ILogger<CoachesService> logger,
    ICoachesRepository coachesRepository,
    IMembershipsRepository membershipsRepository,
    IUserDirectory userDirectory,
    ISportsCatalog sportsCatalog,
    MembershipEnricher enricher,
    MembersNotifier notifier,
    ClubClock clock) : ICoachesService
{
    public async Task<OperationResult<CoachDashboardDto>> GetMyDashboardAsync(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            var assignments = await coachesRepository.GetCurrentAssignmentsOfUser(userId, cancellationToken);
            if (assignments.Count == 0)
                return OperationResult<CoachDashboardDto>.Success(new CoachDashboardDto([]));

            var categories = (await sportsCatalog.GetCategories(assignments.Select(a => a.CategoryId), cancellationToken))
                .ToDictionary(c => c.Id);
            // Mismo conteo que el detalle del deporte: inscripciones vivas (activas y pendientes) por categoría
            var counts = (await membershipsRepository.GetAllEnrollmentCounts(cancellationToken))
                .ToDictionary(c => c.CategoryId);

            var sports = assignments
                .Where(a => categories.ContainsKey(a.CategoryId))
                // Si entrena la categoría con los dos roles (no debería), se muestra una vez, con el de principal
                .GroupBy(a => a.CategoryId)
                .Select(g => g.OrderBy(a => a.Role).First())
                .Select(a =>
                {
                    var category = categories[a.CategoryId];
                    var count = counts.GetValueOrDefault(a.CategoryId);
                    return (category.SportId, category.SportName, Category: new CoachCategoryDto(
                        category.Id,
                        category.Name,
                        category.Gender,
                        category.MinAge,
                        category.MaxAge,
                        category.IsAvailable,
                        a.Role,
                        a.From,
                        count?.ActiveCount ?? 0,
                        count?.PendingCount ?? 0));
                })
                .GroupBy(x => (x.SportId, x.SportName))
                .Select(g =>
                {
                    List<CoachCategoryDto> sportCategories =
                    [
                        .. g.Select(x => x.Category)
                            .OrderBy(c => c.Gender)
                            .ThenBy(c => c.MinAge ?? int.MaxValue)
                            .ThenBy(c => c.Name)
                    ];
                    return new CoachSportDto(
                        g.Key.SportId,
                        g.Key.SportName,
                        sportCategories.Sum(c => c.ActiveCount),
                        sportCategories.Sum(c => c.PendingCount),
                        sportCategories);
                })
                .OrderBy(s => s.SportName)
                .ToList();

            return OperationResult<CoachDashboardDto>.Success(new CoachDashboardDto(sports));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCoachesOperationFailed(nameof(GetMyDashboardAsync), userId, ex);
            return OperationResult<CoachDashboardDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<IReadOnlyList<CoachAssignmentDto>>> SearchAsync(
        Guid? sportId, bool includeEnded, CancellationToken cancellationToken)
    {
        try
        {
            var assignments = await coachesRepository.GetAssignments(sportId, includeEnded, cancellationToken);
            IReadOnlyList<CoachAssignmentDto> result = [.. (await Enrich(assignments, cancellationToken))
                .OrderBy(a => a.SportName)
                .ThenBy(a => a.CategoryName)
                .ThenBy(a => a.Role)
                .ThenBy(a => a.LastName)
                .ThenBy(a => a.FirstName)];
            return OperationResult<IReadOnlyList<CoachAssignmentDto>>.Success(result);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCoachesOperationFailed(nameof(SearchAsync), sportId, ex);
            return OperationResult<IReadOnlyList<CoachAssignmentDto>>.Failure(ex);
        }
    }

    public async Task<OperationResult<CoachAssignmentDto>> AssignAsync(AssignCoachRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await userDirectory.FindByEmail(request.Email?.Trim() ?? string.Empty, cancellationToken)
                ?? throw new MemberUserNotFoundException(request.Email ?? string.Empty);
            var category = (await sportsCatalog.GetCategories([request.CategoryId], cancellationToken)).SingleOrDefault()
                ?? throw new EnrollmentCategoryNotFoundException(request.CategoryId);
            if (!category.IsAvailable)
                throw new CoachCategoryNotAvailableException(category.Id);

            var from = request.From ?? clock.Today;
            var assignment = await coachesRepository.Assign(
                user.Id, category.SportId, category.Id, request.Role, from, cancellationToken);
            var result = (await Enrich([assignment], cancellationToken)).Single();
            await notifier.NotifyAsync(nameof(AssignAsync), () => MembersNotifications.CoachAssigned(result), actorUserId: null);
            return OperationResult<CoachAssignmentDto>.Success(result);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCoachesOperationFailed(nameof(AssignAsync), request.CategoryId, ex);
            return OperationResult<CoachAssignmentDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<bool>> EndAsync(Guid assignmentId, CancellationToken cancellationToken)
    {
        try
        {
            var assignment = await coachesRepository.End(assignmentId, cancellationToken);
            // Los nombres de la categoría y el deporte se completan desde Sports antes de armar el texto
            await notifier.NotifyAsync(nameof(EndAsync), async () =>
                MembersNotifications.CoachEnded((await Enrich([assignment], CancellationToken.None)).Single()), actorUserId: null);
            return OperationResult<bool>.Success(true);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCoachesOperationFailed(nameof(EndAsync), assignmentId, ex);
            return OperationResult<bool>.Failure(ex);
        }
    }

    /// <summary>Completa las asignaciones con los datos del entrenador (Users) y de la categoría (Sports).</summary>
    private async Task<IEnumerable<CoachAssignmentDto>> Enrich(
        IReadOnlyList<CoachAssignmentDataDto> assignments, CancellationToken cancellationToken)
    {
        var users = await enricher.UsersById(assignments.Select(a => a.UserId), cancellationToken);
        var categories = (await sportsCatalog.GetCategories(assignments.Select(a => a.CategoryId), cancellationToken))
            .ToDictionary(c => c.Id);
        var today = clock.Today;

        return assignments.Select(a =>
        {
            var user = users.GetValueOrDefault(a.UserId);
            var category = categories.GetValueOrDefault(a.CategoryId);
            return new CoachAssignmentDto(
                a.Id,
                a.MemberId,
                a.UserId,
                user?.FirstName ?? string.Empty,
                user?.LastName ?? string.Empty,
                user?.Email ?? string.Empty,
                a.SportId,
                category?.SportName ?? string.Empty,
                a.CategoryId,
                category?.Name ?? string.Empty,
                category?.Gender ?? default,
                a.Role,
                a.From,
                a.To,
                a.From <= today && (a.To is null || a.To >= today));
        });
    }
}
