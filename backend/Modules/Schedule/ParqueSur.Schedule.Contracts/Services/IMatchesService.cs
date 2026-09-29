using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Schedule.Contracts.Services;

/// <summary>
/// Partidos con citación. Los gestionan los entrenadores de la categoría y los Admin (<paramref name="isAdmin"/> lo
/// informa la API); los ven, además, los citados y los titulares de sus grupos, que confirman la asistencia.
/// </summary>
public interface IMatchesService
{
    /// <summary>Próximos partidos del usuario: los que entrena y aquellos en que está citado él o alguien de su grupo.</summary>
    Task<OperationResult<IReadOnlyList<MatchDto>>> GetMyUpcomingAsync(Guid userId, bool isAdmin, CancellationToken cancellationToken);

    Task<OperationResult<MatchDto>> GetAsync(Guid userId, bool isAdmin, Guid matchId, CancellationToken cancellationToken);

    /// <summary>Partidos de una categoría (próximos, o todos con <paramref name="includePast"/>). Entrenador o Admin.</summary>
    Task<OperationResult<IReadOnlyList<MatchDto>>> GetByCategoryAsync(
        Guid userId, bool isAdmin, Guid categoryId, bool includePast, CancellationToken cancellationToken);

    Task<OperationResult<MatchDto>> CreateAsync(Guid userId, bool isAdmin, CreateMatchRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MatchDto>> UpdateAsync(Guid userId, bool isAdmin, Guid matchId, UpdateMatchRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MatchDto>> SetCallupsAsync(Guid userId, bool isAdmin, Guid matchId, SetCallupsRequest request, CancellationToken cancellationToken);
    Task<OperationResult<MatchDto>> CancelAsync(Guid userId, bool isAdmin, Guid matchId, CancellationToken cancellationToken);

    /// <summary>Confirma o no la asistencia de un citado: él mismo o su titular.</summary>
    Task<OperationResult<MatchDto>> RespondAsync(
        Guid userId, bool isAdmin, Guid matchId, Guid memberId, RespondCallupRequest request, CancellationToken cancellationToken);
}
