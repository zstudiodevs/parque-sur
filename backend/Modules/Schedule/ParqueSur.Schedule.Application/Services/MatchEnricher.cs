using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Shared.Time;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Schedule.Application.Services;

/// <summary>
/// Completa los partidos con los datos de otros módulos: deporte y categoría (Sports), citados (Members, con su titular)
/// y sus nombres (Users). Lo usan el servicio y los procesos periódicos (recordatorios).
/// </summary>
internal class MatchEnricher(
    IMembersDirectory membersDirectory,
    IUserDirectory userDirectory,
    ISportsCatalog sportsCatalog,
    ClubClock clock)
{
    /// <param name="managed">Miembros por los que responde el usuario (vacío si no hay usuario, p. ej. en un proceso).</param>
    /// <param name="extraMemberIds">Otros miembros de los que hacen falta los datos (p. ej. los que se sacaron de la citación).</param>
    public async Task<EnrichedMatches> EnrichAsync(
        IReadOnlyCollection<MatchDataDto> matches,
        IReadOnlyCollection<Guid> managed,
        CancellationToken cancellationToken,
        IEnumerable<Guid>? extraMemberIds = null)
    {
        var categories = (await sportsCatalog.GetCategories(matches.Select(m => m.CategoryId).Distinct(), cancellationToken))
            .ToDictionary(c => c.Id);
        var memberIds = matches.SelectMany(m => m.Callups).Select(c => c.MemberId).Concat(extraMemberIds ?? []).Distinct().ToList();
        var members = (await membersDirectory.GetMembers(memberIds, cancellationToken)).ToDictionary(m => m.MemberId);
        var users = (await userDirectory.GetByIds(members.Values.Where(m => m.UserId is not null).Select(m => m.UserId!.Value), cancellationToken))
            .ToDictionary(u => u.Id);
        return new EnrichedMatches(categories, members, users, managed.ToHashSet(), clock.UtcNow);
    }
}

/// <summary>Los datos de otros módulos de un grupo de partidos, para armar cada <see cref="MatchDto"/>.</summary>
internal sealed record EnrichedMatches(
    IReadOnlyDictionary<Guid, CategoryInfoDto> Categories,
    IReadOnlyDictionary<Guid, MemberInfoDto> Members,
    IReadOnlyDictionary<Guid, UserSummaryDto> Users,
    IReadOnlySet<Guid> Managed,
    DateTime Now)
{
    public MatchDto ToDto(MatchDataDto match, bool canManage)
    {
        var category = Categories.GetValueOrDefault(match.CategoryId);
        var open = match.Status == MatchStatus.Scheduled && match.StartsAt > Now;
        var callups = match.Callups
            .Select(c =>
            {
                var member = Members.GetValueOrDefault(c.MemberId);
                var user = member?.UserId is { } id ? Users.GetValueOrDefault(id) : null;
                var isMine = Managed.Contains(c.MemberId);
                return new CallupDto(
                    c.MemberId,
                    user?.FirstName ?? member?.FirstName ?? string.Empty,
                    user?.LastName ?? member?.LastName ?? string.Empty,
                    c.Response,
                    c.RespondedAt,
                    c.Note,
                    isMine,
                    open && isMine);
            })
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToList();

        return new MatchDto(
            match.Id,
            match.SportId,
            category?.SportName ?? string.Empty,
            match.CategoryId,
            category?.Name ?? string.Empty,
            category?.Gender ?? default,
            match.StartsAt,
            match.MeetAt,
            match.Opponent,
            match.IsHome,
            match.Location,
            match.Notes,
            match.Status,
            match.CancelledAt,
            canManage,
            callups.Count(c => c.Response == CallupResponse.Confirmed),
            callups.Count(c => c.Response == CallupResponse.Declined),
            callups.Count(c => c.Response == CallupResponse.Pending),
            callups);
    }
}
