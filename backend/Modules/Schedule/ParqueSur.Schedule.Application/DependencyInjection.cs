using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Schedule.Application.Notifications;
using ParqueSur.Schedule.Application.Services;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Schedule.Persistence;

namespace ParqueSur.Schedule.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Requiere los módulos Users (IUserDirectory), Sports (ISportsCatalog), Members (IMembersDirectory) y Notifications
    /// (INotificationPublisher) registrados.
    /// </summary>
    public static IServiceCollection AddScheduleApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSchedulePersistence(configuration);

        services.AddScoped<ScheduleNotifier>();
        services.AddScoped<IMatchesService, MatchesService>();
        return services;
    }
}
