using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Schedule.Contracts.Services;

/// <summary>
/// Eventos de los deportes. Los gestionan los Admin (<paramref name="isAdmin"/> lo informa la API) y la subcomisión del
/// deporte; los ven y contestan (opcional) los jugadores del deporte o de las categorías elegidas y sus titulares.
/// </summary>
public interface ISportEventsService
{
    /// <summary>Próximos eventos del usuario: los de los deportes de su subcomisión y los dirigidos a él o a su grupo.</summary>
    Task<OperationResult<IReadOnlyList<SportEventDto>>> GetMyUpcomingAsync(Guid userId, bool isAdmin, CancellationToken cancellationToken);

    /// <summary>Eventos de un deporte (próximos, o todos con <paramref name="includePast"/>). Admin o subcomisión.</summary>
    Task<OperationResult<IReadOnlyList<SportEventDto>>> GetBySportAsync(
        Guid userId, bool isAdmin, Guid sportId, bool includePast, CancellationToken cancellationToken);

    Task<OperationResult<SportEventDto>> GetAsync(Guid userId, bool isAdmin, Guid eventId, CancellationToken cancellationToken);
    Task<OperationResult<SportEventDto>> CreateAsync(Guid userId, bool isAdmin, CreateSportEventRequest request, CancellationToken cancellationToken);
    Task<OperationResult<SportEventDto>> UpdateAsync(
        Guid userId, bool isAdmin, Guid eventId, UpdateSportEventRequest request, CancellationToken cancellationToken);
    Task<OperationResult<SportEventDto>> CancelAsync(Guid userId, bool isAdmin, Guid eventId, CancellationToken cancellationToken);

    /// <summary>Va o no va: el propio socio o su titular.</summary>
    Task<OperationResult<SportEventDto>> RespondAsync(
        Guid userId, bool isAdmin, Guid eventId, Guid memberId, RespondSportEventRequest request, CancellationToken cancellationToken);
}
