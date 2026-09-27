using System.Diagnostics;
using ParqueSur.API.Extensions;

namespace ParqueSur.API.Observability;

/// <summary>
/// Va después de <c>UseAuthentication</c>: si el request trae un usuario válido, agrega su <c>UserId</c> al scope de los
/// logs (todo lo que registren controladores, servicios y repositorios) y a la traza (<c>user.id</c>). Permite ver en
/// Kibana qué usuarios operan más y qué hizo cada uno.
/// </summary>
internal sealed class UserContextMiddleware(RequestDelegate next, ILogger<UserContextMiddleware> logger)
{
    public const string UserIdKey = "UserId";

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.User.TryGetUserId(out var userId))
        {
            await next(context);
            return;
        }

        var value = userId.ToString();
        // Convención de OpenTelemetry (en Elastic APM queda como labels.user_id de la transacción)
        Activity.Current?.SetTag("user.id", value);
        using (logger.BeginScope(new Dictionary<string, object?> { [UserIdKey] = value }))
            await next(context);
    }
}
