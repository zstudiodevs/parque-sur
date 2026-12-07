using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Exceptions;

namespace ParqueSur.Schedule.Domain.Entities;

/// <summary>
/// La respuesta de un miembro (de Members: aquí solo su Id) a un evento: va o no va. Responder es opcional: quien no
/// contestó no tiene fila y cuenta como que no va. Se crea y modifica solo a través de <see cref="SportEvent"/>.
/// </summary>
internal class SportEventResponse
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EventId { get; private set; }
    public Guid MemberId { get; private set; }
    public CallupResponse Response { get; private set; }
    public DateTime RespondedAt { get; private set; }
    /// <summary>Quién contestó: el propio socio o su titular.</summary>
    public Guid RespondedByUserId { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private SportEventResponse() { }

    internal static SportEventResponse Create(Guid eventId, Guid memberId) => new() { EventId = eventId, MemberId = memberId };

    internal void Respond(CallupResponse response, Guid respondedByUserId, DateTime now)
    {
        if (response is not (CallupResponse.Confirmed or CallupResponse.Declined))
            throw new SportEventResponseInvalidException(response);

        Response = response;
        RespondedAt = now;
        RespondedByUserId = respondedByUserId;
    }
}
