using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ParqueSur.API.Extensions;
using ParqueSur.API.Observability;

namespace ParqueSur.API.RateLimiting;

/// <summary>Nombres de las políticas de <see cref="RateLimitingExtensions.AddAuthRateLimiting"/>.</summary>
public static class RateLimitPolicies
{
    public const string Login = "auth-login";
    public const string Register = "auth-register";
    public const string ForgotPassword = "auth-forgot-password";

    /// <summary>Código del <see cref="ProblemDetails"/> del 429 (extensión <c>code</c>).</summary>
    public const string RejectedCode = "TooManyRequests";
}

public static class RateLimitingExtensions
{
    private const string UnknownClient = "unknown";

    /// <summary>
    /// Límite de pedidos por IP para login, registro y recuperar la contraseña (ventana fija, sin cola). Al superarlo,
    /// 429 como <see cref="ProblemDetails"/> con <c>code</c> = <see cref="RateLimitPolicies.RejectedCode"/> y el header
    /// <c>Retry-After</c>. La IP es la del socio: detrás del proxy de Render la resuelve
    /// <c>ASPNETCORE_FORWARDEDHEADERS_ENABLED</c>. Con <c>RateLimiting:Enabled</c> = false las políticas no limitan.
    /// </summary>
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(RateLimitingOptions.SectionName).Get<RateLimitingOptions>() ?? new RateLimitingOptions();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicies.Login, context => Partition(context, RateLimitPolicies.Login, settings.Login, settings.Enabled));
            options.AddPolicy(RateLimitPolicies.Register, context => Partition(context, RateLimitPolicies.Register, settings.Register, settings.Enabled));
            options.AddPolicy(RateLimitPolicies.ForgotPassword, context =>
                Partition(context, RateLimitPolicies.ForgotPassword, settings.ForgotPassword, settings.Enabled));
            options.OnRejected = OnRejected;
        });
        return services;
    }

    private static RateLimitPartition<string> Partition(HttpContext context, string policy, RateLimitRule rule, bool enabled)
    {
        if (!enabled)
            return RateLimitPartition.GetNoLimiter(string.Empty);

        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? UnknownClient;
        return RateLimitPartition.GetFixedWindowLimiter($"{policy}:{clientIp}", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rule.PermitLimit,
            Window = rule.Window,
            QueueLimit = 0,
            AutoReplenishment = true,
        });
    }

    private static async ValueTask OnRejected(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            httpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);

        httpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(RateLimitingExtensions).FullName!)
            .LogRequestRateLimited(httpContext.Request.Path.Value ?? string.Empty, httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownClient);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = "Too many requests. Try again later.",
        };
        problem.Extensions[OperationResultExtensions.ErrorCodeExtension] = RateLimitPolicies.RejectedCode;

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>()
            .WriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem });
    }
}
