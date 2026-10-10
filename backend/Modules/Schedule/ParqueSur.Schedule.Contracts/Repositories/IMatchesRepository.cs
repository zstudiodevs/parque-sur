using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;

namespace ParqueSur.Schedule.Contracts.Repositories;

/// <summary>Partidos y sus citaciones. Deportes y categorías viven en Sports y los socios en Members: aquí solo sus Ids.</summary>
public interface IMatchesRepository
{
    Task<MatchDataDto> Get(Guid matchId, CancellationToken cancellationToken);

    /// <summary>Partidos de la categoría desde <paramref name="fromUtc"/> (todos si es null), por fecha.</summary>
    Task<IReadOnlyList<MatchDataDto>> GetByCategory(Guid categoryId, DateTime? fromUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Partidos desde <paramref name="fromUtc"/> en que está citado alguno de <paramref name="memberIds"/> o que son de
    /// alguna de <paramref name="categoryIds"/>, por fecha (incluye los suspendidos).
    /// </summary>
    Task<IReadOnlyList<MatchDataDto>> GetUpcoming(
        IReadOnlyCollection<Guid> memberIds, IReadOnlyCollection<Guid> categoryIds, DateTime fromUtc, CancellationToken cancellationToken);

    Task<MatchDataDto> Create(
        Guid sportId, Guid categoryId, MatchDetails details, IReadOnlyCollection<Guid> calledMemberIds, Guid createdByUserId,
        CancellationToken cancellationToken);

    Task<MatchDataDto> Update(Guid matchId, MatchDetails details, CancellationToken cancellationToken);

    /// <summary>Deja citados exactamente a esos miembros: conserva la respuesta de los que ya estaban.</summary>
    Task<MatchDataDto> SetCallups(Guid matchId, IReadOnlyCollection<Guid> memberIds, CancellationToken cancellationToken);

    Task<MatchDataDto> Cancel(Guid matchId, CancellationToken cancellationToken);

    /// <summary>Partidos programados, sin recordatorio, que empiezan entre <paramref name="fromUtc"/> y <paramref name="toUtc"/>.</summary>
    Task<IReadOnlyList<MatchDataDto>> GetDueForReminder(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    /// <summary>Registra que ya se mandó el recordatorio del partido.</summary>
    Task MarkReminded(Guid matchId, CancellationToken cancellationToken);

    Task<MatchDataDto> Respond(
        Guid matchId, Guid memberId, CallupResponse response, string? note, Guid respondedByUserId, CancellationToken cancellationToken);
}
