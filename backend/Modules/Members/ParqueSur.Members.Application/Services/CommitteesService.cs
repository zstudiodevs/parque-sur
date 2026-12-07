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

/// <summary>
/// Subcomisiones de los deportes. Integrarla no es un rol de Identity: es una asignación vigente, como la de los
/// entrenadores, y da permiso sobre los partidos y entrenamientos de todas las categorías del deporte (Schedule lo
/// consulta con <c>IMembersDirectory.GetCurrentCommitteeSportIds</c>).
/// </summary>
internal class CommitteesService(
    ILogger<CommitteesService> logger,
    ICommitteesRepository committeesRepository,
    IMembershipsRepository membershipsRepository,
    IUserDirectory userDirectory,
    ISportsCatalog sportsCatalog,
    MembershipEnricher enricher,
    MembersNotifier notifier,
    ClubClock clock) : ICommitteesService
{
    public async Task<OperationResult<CommitteeDashboardDto>> GetMyDashboardAsync(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            var assignments = await committeesRepository.GetCurrentAssignmentsOfUser(userId, cancellationToken);
            if (assignments.Count == 0)
                return OperationResult<CommitteeDashboardDto>.Success(new CommitteeDashboardDto([]));

            var from = assignments.GroupBy(a => a.SportId).ToDictionary(g => g.Key, g => g.Min(a => a.From));
            var sports = (await sportsCatalog.GetAllSports(cancellationToken)).Where(s => from.ContainsKey(s.Id));
            // Mismo conteo que el detalle del deporte y el panel del entrenador: inscripciones vivas por categoría
            var counts = (await membershipsRepository.GetAllEnrollmentCounts(cancellationToken))
                .ToDictionary(c => c.CategoryId);

            var result = sports
                .Select(sport =>
                {
                    List<CommitteeCategoryDto> categories =
                    [
                        .. sport.Categories
                            .Where(c => c.IsActive)
                            .Select(c =>
                            {
                                var count = counts.GetValueOrDefault(c.Id);
                                return new CommitteeCategoryDto(
                                    c.Id, c.Name, c.Gender, c.MinAge, c.MaxAge, count?.ActiveCount ?? 0, count?.PendingCount ?? 0);
                            }),
                    ];
                    return new CommitteeSportDto(
                        sport.Id,
                        sport.Name,
                        from[sport.Id],
                        categories.Sum(c => c.ActiveCount),
                        categories.Sum(c => c.PendingCount),
                        categories);
                })
                .OrderBy(s => s.SportName)
                .ToList();

            return OperationResult<CommitteeDashboardDto>.Success(new CommitteeDashboardDto(result));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCommitteesOperationFailed(nameof(GetMyDashboardAsync), userId, ex);
            return OperationResult<CommitteeDashboardDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<IReadOnlyList<CommitteeAssignmentDto>>> SearchAsync(
        Guid? sportId, bool includeEnded, CancellationToken cancellationToken)
    {
        try
        {
            var assignments = await committeesRepository.GetAssignments(sportId, includeEnded, cancellationToken);
            IReadOnlyList<CommitteeAssignmentDto> result = [.. (await Enrich(assignments, cancellationToken))
                .OrderBy(a => a.SportName)
                .ThenBy(a => a.LastName)
                .ThenBy(a => a.FirstName)];
            return OperationResult<IReadOnlyList<CommitteeAssignmentDto>>.Success(result);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCommitteesOperationFailed(nameof(SearchAsync), sportId, ex);
            return OperationResult<IReadOnlyList<CommitteeAssignmentDto>>.Failure(ex);
        }
    }

    public async Task<OperationResult<CommitteeAssignmentDto>> AssignAsync(AssignCommitteeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await userDirectory.FindByEmail(request.Email?.Trim() ?? string.Empty, cancellationToken)
                ?? throw new MemberUserNotFoundException(request.Email ?? string.Empty);
            var sport = (await sportsCatalog.GetSports([request.SportId], cancellationToken)).SingleOrDefault()
                ?? throw new CommitteeSportNotFoundException(request.SportId);
            if (!sport.IsActive)
                throw new CommitteeSportNotAvailableException(sport.Id);

            var from = request.From ?? clock.Today;
            var assignment = await committeesRepository.Assign(user.Id, sport.Id, from, cancellationToken);
            var result = (await Enrich([assignment], cancellationToken)).Single();
            await notifier.NotifyAsync(nameof(AssignAsync), () => MembersNotifications.CommitteeAssigned(result), actorUserId: null);
            return OperationResult<CommitteeAssignmentDto>.Success(result);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCommitteesOperationFailed(nameof(AssignAsync), request.SportId, ex);
            return OperationResult<CommitteeAssignmentDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<bool>> EndAsync(Guid assignmentId, CancellationToken cancellationToken)
    {
        try
        {
            var assignment = await committeesRepository.End(assignmentId, cancellationToken);
            await notifier.NotifyAsync(nameof(EndAsync), async () =>
                MembersNotifications.CommitteeEnded((await Enrich([assignment], CancellationToken.None)).Single()), actorUserId: null);
            return OperationResult<bool>.Success(true);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogCommitteesOperationFailed(nameof(EndAsync), assignmentId, ex);
            return OperationResult<bool>.Failure(ex);
        }
    }

    /// <summary>Completa las asignaciones con los datos del socio (Users) y el nombre del deporte (Sports).</summary>
    private async Task<IEnumerable<CommitteeAssignmentDto>> Enrich(
        IReadOnlyList<CommitteeAssignmentDataDto> assignments, CancellationToken cancellationToken)
    {
        var users = await enricher.UsersById(assignments.Select(a => a.UserId), cancellationToken);
        var sports = (await sportsCatalog.GetSports(assignments.Select(a => a.SportId), cancellationToken))
            .ToDictionary(s => s.Id);
        var today = clock.Today;

        return assignments.Select(a =>
        {
            var user = users.GetValueOrDefault(a.UserId);
            return new CommitteeAssignmentDto(
                a.Id,
                a.MemberId,
                a.UserId,
                user?.FirstName ?? string.Empty,
                user?.LastName ?? string.Empty,
                user?.Email ?? string.Empty,
                a.SportId,
                sports.GetValueOrDefault(a.SportId)?.Name ?? string.Empty,
                a.From,
                a.To,
                a.From <= today && (a.To is null || a.To >= today));
        });
    }
}
