using System.Diagnostics;
using System.Reflection;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ParqueSur.API.Observability;

public static class ObservabilityExtensions
{
    /// <summary>Variable estándar de OpenTelemetry: sin ella no se exporta nada (desarrollo local y tests).</summary>
    public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";
    private const string DefaultServiceName = "parquesur-api";

    /// <summary>
    /// Logs, trazas y métricas con OpenTelemetry. Los logs incluyen los scopes (CorrelationId, ClientIp, UserId) y quedan
    /// asociados a la traza del request. Se exportan por OTLP (a Elastic APM Server en Docker) solo si
    /// <see cref="OtlpEndpointKey"/> está configurado; el resto de la configuración sale de las variables <c>OTEL_*</c>.
    /// </summary>
    public static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
    {
        // TraceId/SpanId también en el scope de los logs de consola
        builder.Logging.Configure(options =>
            options.ActivityTrackingOptions = ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId);

        if (string.IsNullOrWhiteSpace(builder.Configuration[OtlpEndpointKey]))
            return builder;

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(builder.Configuration["OTEL_SERVICE_NAME"] ?? DefaultServiceName, serviceVersion: version)
                .AddAttributes([new("deployment.environment.name", builder.Environment.EnvironmentName)]))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options => options.Filter = context => !IsHealthCheck(context.Request.Path))
                .AddHttpClientInstrumentation()
                .AddSqlClientInstrumentation())
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithLogging(_ => { }, options =>
            {
                options.IncludeScopes = true;
                options.IncludeFormattedMessage = true;
            })
            .UseOtlpExporter();

        return builder;
    }

    /// <summary><see cref="RequestContextMiddleware"/> al principio del pipeline.</summary>
    public static IApplicationBuilder UseRequestContext(this IApplicationBuilder app) =>
        app.UseWhen(context => !IsHealthCheck(context.Request.Path), branch => branch.UseMiddleware<RequestContextMiddleware>());

    /// <summary><see cref="UserContextMiddleware"/>: después de <c>UseAuthentication</c>.</summary>
    public static IApplicationBuilder UseUserContext(this IApplicationBuilder app) => app.UseMiddleware<UserContextMiddleware>();

    public const string HealthPath = "/health";

    private static bool IsHealthCheck(PathString path) => path.StartsWithSegments(HealthPath);
}
