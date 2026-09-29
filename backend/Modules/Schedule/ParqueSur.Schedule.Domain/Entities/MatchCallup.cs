using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Exceptions;

namespace ParqueSur.Schedule.Domain.Entities;

/// <summary>
/// Un miembro (de Members: aquí solo su Id) citado a un partido, con su respuesta. Se crea y modifica solo a través de
/// <see cref="Match"/>.
/// </summary>
internal class MatchCallup
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MatchId { get; private set; }
    public Guid MemberId { get; private set; }
    public CallupResponse Response { get; private set; } = CallupResponse.Pending;
    public DateTime? RespondedAt { get; private set; }
    /// <summary>Quién contestó: el propio jugador o su titular.</summary>
    public Guid? RespondedByUserId { get; private set; }
    /// <summary>Aclaración opcional (p. ej. el motivo de no ir).</summary>
    public string? Note { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private MatchCallup() { }

    internal static MatchCallup Create(Guid matchId, Guid memberId) => new() { MatchId = matchId, MemberId = memberId };

    /// <summary>Va o no va; se puede cambiar de opinión mientras el partido siga abierto.</summary>
    internal void Respond(CallupResponse response, string? note, Guid respondedByUserId, DateTime now)
    {
        if (response is not (CallupResponse.Confirmed or CallupResponse.Declined))
            throw new CallupResponseInvalidException(response);

        Note = Match.Optional(note, MatchConstants.CallupNoteMaxLength, v => new CallupNoteMaxLengthException(v));
        Response = response;
        RespondedAt = now;
        RespondedByUserId = respondedByUserId;
    }
}
