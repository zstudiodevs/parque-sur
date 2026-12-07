using Microsoft.Extensions.Logging;
using ParqueSur.Members.Application.Exceptions;
using ParqueSur.Members.Application.Extensions;
using ParqueSur.Members.Application.Notifications;
using ParqueSur.Members.Contracts;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Sports.Contracts;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Members.Application.Services;

internal class CoachesService(
    ILogger<CoachesService> logger,
    ICoachesRepository coachesRepository,
    ICommitteesRepository committeesRepository,
    IMembershipsRepository membershipsRepository,
    IUserDirectory userDirectory,
    ISportsCatalog sportsCatalog,
    MembershipEnricher enricher,
    MembersNotifier notifier,
    ClubClock clock) : ICoachesService
{
    /// <summary>Hasta esta edad (real) el plantel muestra también el contacto del titular.</summary>
    private const int AdultAge = 18;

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

    public async Task<OperationResult<CoachRosterDto>> GetMyRosterAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken)
    {
        try
        {
            // Solo quien entrena hoy la categoría o integra la subcomisión de su deporte (y sigue siendo socio activo)
            // ve su plantel
            var assignment = (await coachesRepository.GetCurrentAssignmentsOfUser(userId, cancellationToken))
                .Where(a => a.CategoryId == categoryId)
                .OrderBy(a => a.Role)
                .FirstOrDefault();
            // Sin asignación a la categoría, la subcomisión: sin ninguna, 403 sin revelar si la categoría existe
            IReadOnlyList<Guid> committeeSportIds = assignment is null
                ? [.. (await committeesRepository.GetCurrentAssignmentsOfUser(userId, cancellationToken)).Select(a => a.SportId)]
                : [];
            if (assignment is null && committeeSportIds.Count == 0)
                throw new NotCoachOfCategoryException(categoryId);

            var category = (await sportsCatalog.GetCategories([categoryId], cancellationToken)).SingleOrDefault()
                ?? throw new EnrollmentCategoryNotFoundException(categoryId);
            if (assignment is null && !committeeSportIds.Contains(category.SportId))
                throw new NotCoachOfCategoryException(categoryId);

            var entries = await membershipsRepository.GetCategoryRoster(categoryId, cancellationToken);
            var users = await enricher.UsersById(
                entries.SelectMany(e => new[] { e.UserId, e.HolderUserId }).OfType<Guid>(), cancellationToken);
            var today = clock.Today;

            var players = entries
                .Select(e =>
                {
                    var user = e.UserId is { } id ? users.GetValueOrDefault(id) : null;
                    var birthDate = user?.BirthDate ?? e.BirthDate;
                    // Los menores de edad (con o sin cuenta) llevan el contacto del titular de su afiliación
                    var holder = !e.IsHolder && e.HolderUserId is { } holderId ? users.GetValueOrDefault(holderId) : null;
                    var isMinor = birthDate is { } born && Age.On(born, today) < AdultAge;
                    return new RosterPlayerDto(
                        e.MemberId,
                        e.EnrollmentId,
                        e.MemberNumber,
                        user?.FirstName ?? e.FirstName ?? string.Empty,
                        user?.LastName ?? e.LastName ?? string.Empty,
                        birthDate,
                        birthDate is { } date ? SportAge.For(date, today.Year) : null,
                        user?.Gender ?? e.Gender,
                        e.Status,
                        e.UserId is not null,
                        user?.Email,
                        user?.PhoneNumber,
                        isMinor && holder is not null
                            ? new RosterContactDto(holder.FirstName, holder.LastName, holder.Email, holder.PhoneNumber)
                            : null);
                })
                // Primero los activos; los pendientes esperan la aprobación de la administración
                .OrderBy(p => p.Status == EnrollmentStatus.Active ? 0 : 1)
                .ThenBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToList();

            return OperationResult<CoachRosterDto>.Success(new CoachRosterDto(
                category.SportId,
                category.SportName,
                category.Id,
                category.Name,
                category.Gender,
                category.MinAge,
                category.MaxAge,
                assignment?.Role,
                today.Year,
                players.Count(p => p.Status == EnrollmentStatus.Active),
                players.Count(p => p.Status == EnrollmentStatus.Pending),
                players));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCoachesOperationFailed(nameof(GetMyRosterAsync), categoryId, ex);
            return OperationResult<CoachRosterDto>.Failure(ex);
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
