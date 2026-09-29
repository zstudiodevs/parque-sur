using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Schedule.Contracts.Dtos;

/// <summary>
/// Partido de una categoría con su citación. Los instantes van en UTC. <paramref name="CanManage"/>: el usuario lo puede
/// editar, citar y suspender (entrena la categoría o es Admin).
/// </summary>
/// <param name="MeetAt">Horario de presentación (antes del partido), si se indicó.</param>
/// <param name="IsHome">Local (true) o visitante.</param>
public record MatchDto(
    Guid Id,
    Guid SportId,
    string SportName,
    Guid CategoryId,
    string CategoryName,
    CategoryGender CategoryGender,
    DateTime StartsAt,
    DateTime? MeetAt,
    string Opponent,
    bool IsHome,
    string? Location,
    string? Notes,
    MatchStatus Status,
    DateTime? CancelledAt,
    bool CanManage,
    int ConfirmedCount,
    int DeclinedCount,
    int PendingCount,
    IReadOnlyList<CallupDto> Callups);

/// <param name="IsMine">El usuario responde por este citado: es él o alguien de su grupo (si es el titular).</param>
/// <param name="CanRespond"><paramref name="IsMine"/> y el partido sigue abierto (programado y sin empezar).</param>
public record CallupDto(
    Guid MemberId,
    string FirstName,
    string LastName,
    CallupResponse Response,
    DateTime? RespondedAt,
    string? Note,
    bool IsMine,
    bool CanRespond);

/// <summary>Alta de un partido (lo hace un entrenador de la categoría o un Admin) con los citados.</summary>
/// <param name="StartsAt">Inicio, con zona (el frontend lo manda en UTC).</param>
/// <param name="CalledMemberIds">Miembros con inscripción activa en la categoría.</param>
public record CreateMatchRequest(
    Guid CategoryId,
    DateTime StartsAt,
    DateTime? MeetAt,
    string Opponent,
    bool IsHome,
    string? Location,
    string? Notes,
    IReadOnlyList<Guid>? CalledMemberIds);

public record UpdateMatchRequest(
    DateTime StartsAt,
    DateTime? MeetAt,
    string Opponent,
    bool IsHome,
    string? Location,
    string? Notes);

/// <summary>La citación completa: los que no están en la lista dejan de estar citados.</summary>
public record SetCallupsRequest(IReadOnlyList<Guid> MemberIds);

public record RespondCallupRequest(CallupResponse Response, string? Note);

/// <summary>Lo que el repositorio sabe de un partido (los nombres los completa el servicio).</summary>
public record MatchDataDto(
    Guid Id,
    Guid SportId,
    Guid CategoryId,
    DateTime StartsAt,
    DateTime? MeetAt,
    string Opponent,
    bool IsHome,
    string? Location,
    string? Notes,
    MatchStatus Status,
    DateTime? CancelledAt,
    Guid CreatedByUserId,
    IReadOnlyList<CallupDataDto> Callups);

public record CallupDataDto(
    Guid MemberId,
    CallupResponse Response,
    DateTime? RespondedAt,
    Guid? RespondedByUserId,
    string? Note);

/// <summary>Datos de un partido que se guardan (alta o edición).</summary>
public record MatchDetails(
    DateTime StartsAt,
    DateTime? MeetAt,
    string Opponent,
    bool IsHome,
    string? Location,
    string? Notes);
