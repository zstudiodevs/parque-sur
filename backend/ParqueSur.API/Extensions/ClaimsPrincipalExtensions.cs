using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out userId);

    /// <summary>Cumple la política <see cref="Policies.Staff"/> (Admin o Secretaría).</summary>
    public static bool IsStaff(this ClaimsPrincipal principal) =>
        Policies.StaffRoles.Any(principal.IsInRole);
}
