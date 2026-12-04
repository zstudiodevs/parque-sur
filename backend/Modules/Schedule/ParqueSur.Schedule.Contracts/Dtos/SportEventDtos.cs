using ParqueSur.Schedule.Contracts.Enums;

namespace ParqueSur.Schedule.Contracts.Dtos;

/// <summary>
/// Evento de un deporte, dirigido a todo el deporte (<paramref name="Categories"/> vacío) o a algunas de sus categorías.
/// Los instantes van en UTC. Responder es opcional: quien no contestó cuenta como que no va.
/// </summary>
/// <param name="CanManage">El usuario lo puede editar y suspender (Admin o subcomisión del deporte).</param>
/// <param name="InvitedCount">Socios a los que va dirigido: jugadores con inscripción activa del deporte o de sus categorías.</param>
/// <param name="NotGoingCount">Los que dijeron que no van más los que no contestaron.</param>
/// <param name="Attendees">
/// Para quien gestiona, todos los invitados; para los demás, solo aquellos por los que responde (él y su grupo).
/// </param>
public record SportEventDto(
    Guid Id,
    Guid SportId,
    string SportName,
    IReadOnlyList<SportEventCategoryDto> Categories,
    string Title,
    string? Description,
    DateTime StartsAt,
    DateTime? EndsAt,
    string? Location,
    SportEventStatus Status,
    DateTime? CancelledAt,
    bool CanManage,
    int InvitedCount,
    int GoingCount,
    int NotGoingCount,
    int NoResponseCount,
    IReadOnlyList<SportEventAttendeeDto> Attendees);

public record SportEventCategoryDto(Guid Id, string Name);

/// <param name="Response"><c>Pending</c> = no contestó (cuenta como que no va).</param>
/// <param name="IsMine">El usuario responde por este socio: es él o alguien de su grupo (si es el titular).</param>
/// <param name="CanRespond"><paramref name="IsMine"/> y el evento sigue abierto (programado y sin empezar).</param>
public record SportEventAttendeeDto(
    Guid MemberId,
    string FirstName,
    string LastName,
    string CategoryName,
    CallupResponse Response,
    DateTime? RespondedAt,
    bool IsMine,
    bool CanRespond);

/// <summary>Alta de un evento (Admin o subcomisión del deporte).</summary>
/// <param name="CategoryIds">Categorías activas del deporte; vacío o null = todo el deporte.</param>
/// <param name="StartsAt">Inicio, con zona (el frontend lo manda en UTC).</param>
public record CreateSportEventRequest(
    Guid SportId,
    IReadOnlyList<Guid>? CategoryIds,
    string Title,
    string? Description,
    DateTime StartsAt,
    DateTime? EndsAt,
    string? Location);

public record UpdateSportEventRequest(
    IReadOnlyList<Guid>? CategoryIds,
    string Title,
    string? Description,
    DateTime StartsAt,
    DateTime? EndsAt,
    string? Location);

public record RespondSportEventRequest(CallupResponse Response);

/// <summary>Lo que el repositorio sabe de un evento (los nombres y los invitados los completa el servicio).</summary>
public record SportEventDataDto(
    Guid Id,
    Guid SportId,
    IReadOnlyList<Guid> CategoryIds,
    string Title,
    string? Description,
    DateTime StartsAt,
    DateTime? EndsAt,
    string? Location,
    SportEventStatus Status,
    DateTime? CancelledAt,
    Guid CreatedByUserId,
    IReadOnlyList<SportEventResponseDataDto> Responses);

public record SportEventResponseDataDto(Guid MemberId, CallupResponse Response, DateTime RespondedAt, Guid RespondedByUserId);

/// <summary>Datos de un evento que se guardan (alta o edición).</summary>
public record SportEventDetails(
    IReadOnlyList<Guid> CategoryIds,
    string Title,
    string? Description,
    DateTime StartsAt,
    DateTime? EndsAt,
    string? Location);
