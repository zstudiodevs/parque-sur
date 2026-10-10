using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ParqueSur.Shared.Infrastructure.Jobs;

public static class RecurringJobExtensions
{
    /// <summary>
    /// Clave de configuración para apagar todos los procesos periódicos (<c>false</c>), p. ej. en los tests de la API,
    /// donde el reloj es fijo y no deben correr solos.
    /// </summary>
    public const string EnabledKey = "Jobs:Enabled";

    private static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Registra el job (scoped, para usarlo también a mano o en tests) y, si los procesos están habilitados, el servicio
    /// que lo ejecuta cada <paramref name="interval"/>.
    /// </summary>
    public static IServiceCollection AddRecurringJob<TJob>(this IServiceCollection services, IConfiguration configuration, TimeSpan interval)
        where TJob : class, IRecurringJob
    {
        services.AddScoped<TJob>();
        if (IsEnabled(configuration))
        {
            services.AddSingleton<IHostedService>(sp => new RecurringJobService<TJob>(
                sp.GetRequiredService<IServiceScopeFactory>(),
                sp.GetRequiredService<ILogger<RecurringJobService<TJob>>>(),
                interval,
                StartDelay));
        }
        return services;
    }

    /// <summary>Habilitados salvo que <see cref="EnabledKey"/> sea <c>false</c>.</summary>
    public static bool IsEnabled(IConfiguration configuration) =>
        !bool.TryParse(configuration[EnabledKey], out var enabled) || enabled;
}
