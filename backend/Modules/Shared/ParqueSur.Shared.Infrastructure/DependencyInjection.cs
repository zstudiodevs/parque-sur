using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ParqueSur.Shared.Time;

namespace ParqueSur.Shared.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Clave de configuración con el Id IANA de la zona horaria del club.</summary>
    public const string TimeZoneKey = "Club:TimeZone";

    /// <summary>
    /// Reloj del club (<see cref="TimeProvider"/> del sistema salvo que ya haya uno registrado, p. ej. en los tests), el
    /// interceptor de auditoría y la dirección del frontend (<see cref="AppUrls"/>). Idempotente: lo llama la
    /// persistencia de cada módulo.
    /// </summary>
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(sp => new ClubClock(
            sp.GetRequiredService<TimeProvider>(), ClubClock.FindTimeZone(configuration[TimeZoneKey])));
        services.TryAddSingleton<AuditTimestampsInterceptor>();
        services.TryAddSingleton(new AppUrls(
            string.IsNullOrWhiteSpace(configuration[AppUrls.FrontendUrlKey]) ? AppUrls.DefaultFrontendUrl : configuration[AppUrls.FrontendUrlKey]!));
        return services;
    }
}
