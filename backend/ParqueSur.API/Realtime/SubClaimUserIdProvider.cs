using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ParqueSur.API.Realtime;

/// <summary>
/// El usuario de una conexión es el claim <c>sub</c> del JWT (con <c>MapInboundClaims = false</c> no existe el
/// <c>NameIdentifier</c> que SignalR usa por defecto).
/// </summary>
internal sealed class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
}
