using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Schedule.Application.Jobs;
using ParqueSur.Schedule.Application.Notifications;
using ParqueSur.Schedule.Application.Services;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Schedule.Persistence;
using ParqueSur.Shared.Infrastructure.Jobs;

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
        services.AddScoped<MatchEnricher>();
        services.AddScoped<ScheduleAccess>();
        services.AddScoped<IMatchesService, MatchesService>();
        services.AddScoped<ITrainingsService, TrainingsService>();
        services.AddScoped<ISportEventsService, SportEventsService>();
        services.AddRecurringJob<MatchRemindersJob>(configuration, MatchRemindersJob.Interval);
        return services;
    }
}
