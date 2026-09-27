using System.Diagnostics;
using System.Text.RegularExpressions;
using ParqueSur.API.Extensions;

namespace ParqueSur.API.Observability;

/// <summary>
/// Primer middleware de cada request: fija su <c>CorrelationId</c> (el del header <see cref="CorrelationIdHeader"/> si
/// viene uno válido; si no, el TraceId de OpenTelemetry, así logs y trazas comparten el mismo id), lo devuelve en la
/// respuesta y lo pone, junto con la IP del cliente, en el scope de todos los logs del request. Registra el inicio y el
/// fin (status, duración y usuario).
/// </summary>
internal sealed partial class RequestContextMiddleware(RequestDelegate next, ILogger<RequestContextMiddleware> logger)
{
    public const string CorrelationIdHeader = "X-Correlation-Id";
    public const string CorrelationIdKey = "CorrelationId";
    public const string ClientIpKey = "ClientIp";
    private const int MaxCorrelationIdLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers[CorrelationIdHeader].ToString());
        context.Items[CorrelationIdKey] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdHeader] = correlationId;
            return Task.CompletedTask;
        });
        Activity.Current?.SetTag("correlation.id", correlationId);

        // La IP real llega por X-Forwarded-For cuando la API está detrás del proxy (ASPNETCORE_FORWARDEDHEADERS_ENABLED)
        var clientIp = context.Connection.RemoteIpAddress?.ToString();
        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            [CorrelationIdKey] = correlationId,
            [ClientIpKey] = clientIp,
        });

        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? string.Empty;
        var startedAt = Stopwatch.GetTimestamp();
        logger.LogRequestStarted(method, path);
        try
        {
            await next(context);
        }
        finally
        {
            // context.User ya lo completó la autenticación (el usuario del token, aunque luego se haya rechazado el request)
            var userId = context.User.TryGetUserId(out var id) ? id.ToString() : null;
            logger.LogRequestFinished(method, path, context.Response.StatusCode, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, userId);
        }
    }

    private string ResolveCorrelationId(string received)
    {
        if (received.Length > 0)
        {
            if (received.Length <= MaxCorrelationIdLength && ValidCorrelationId().IsMatch(received))
                return received;
            logger.LogInvalidCorrelationId(received.Length);
        }

        return Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
    }

    [GeneratedRegex("^[A-Za-z0-9._:-]+$")]
    private static partial Regex ValidCorrelationId();
}
