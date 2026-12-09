using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Extensions;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Services;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Personal del club: quién tiene los roles de <see cref="Roles.All"/> (solo Admin). El cambio llega al access token
/// del usuario en su siguiente login o refresh (como mucho, lo que dura el access token).
/// </summary>
[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/[controller]")]
public class StaffController(IStaffService staffService) : ControllerBase
{
    /// <summary>Usuarios con algún rol, por apellido.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StaffMemberDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStaff(CancellationToken cancellationToken)
    {
        var result = await staffService.GetStaffAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Da un rol (<c>Admin</c> o <c>Secretary</c>) al usuario con ese email.</summary>
    [HttpPost]
    [ProducesResponseType<StaffMemberDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign([FromBody] AssignStaffRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await staffService.AssignRoleAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Quita un rol. Un Admin no puede quitarse su propio rol Admin.</summary>
    [HttpDelete("{userId:guid}/roles/{role}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(Guid userId, string role, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var actorUserId))
            return Unauthorized();

        var result = await staffService.RemoveRoleAsync(actorUserId, userId, role, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }
}
