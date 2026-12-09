using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;

namespace ParqueSur.Schedule.Contracts.Repositories;

/// <summary>Eventos de los deportes y sus respuestas. Deportes y categorías viven en Sports y los socios en Members.</summary>
public interface ISportEventsRepository
{
    Task<SportEventDataDto> Get(Guid eventId, CancellationToken cancellationToken);

    /// <summary>Eventos del deporte desde <paramref name="fromUtc"/> (todos si es null), por fecha.</summary>
    Task<IReadOnlyList<SportEventDataDto>> GetBySport(Guid sportId, DateTime? fromUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Eventos desde <paramref name="fromUtc"/> (incluidos los suspendidos), por fecha: todos los de
    /// <paramref name="sportIds"/> y los de los deportes de <paramref name="playerCategories"/> dirigidos a todo el
    /// deporte o a alguna de esas categorías.
    /// </summary>
    Task<IReadOnlyList<SportEventDataDto>> GetUpcoming(
        IReadOnlyCollection<Guid> sportIds,
        IReadOnlyCollection<(Guid SportId, Guid CategoryId)> playerCategories,
        DateTime fromUtc,
        CancellationToken cancellationToken);

    Task<SportEventDataDto> Create(Guid sportId, SportEventDetails details, Guid createdByUserId, CancellationToken cancellationToken);
    Task<SportEventDataDto> Update(Guid eventId, SportEventDetails details, CancellationToken cancellationToken);
    Task<SportEventDataDto> Cancel(Guid eventId, CancellationToken cancellationToken);

    Task<SportEventDataDto> Respond(
        Guid eventId, Guid memberId, CallupResponse response, Guid respondedByUserId, CancellationToken cancellationToken);
}
