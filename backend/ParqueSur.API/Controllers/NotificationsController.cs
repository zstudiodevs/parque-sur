using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Extensions;
using ParqueSur.Notifications.Contracts.Channels;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.API.Controllers;

/// <summary>Las notificaciones del usuario de la sesión. Las nuevas llegan también en tiempo real por el hub.</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class NotificationsController(INotificationsService notificationsService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<NotificationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await notificationsService.GetMineAsync(userId, unreadOnly, page, pageSize, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Por qué canales salen los avisos además de la app (la configuración del servidor).</summary>
    [HttpGet("channels")]
    [ProducesResponseType<NotificationChannels>(StatusCodes.Status200OK)]
    public IActionResult GetChannels([FromServices] NotificationChannels channels) => Ok(channels);

    [HttpGet("unread-count")]
    [ProducesResponseType<UnreadCountDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await notificationsService.GetUnreadCountAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpPost("{notificationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid notificationId, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await notificationsService.MarkReadAsync(userId, notificationId, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await notificationsService.MarkAllReadAsync(userId, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }
}
