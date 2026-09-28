using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ParqueSur.Notifications.Application.Publishing;
using ParqueSur.Notifications.Application.Services;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Notifications.Persistence;

namespace ParqueSur.Notifications.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registrar antes que los módulos que publican notificaciones (Members). El envío en tiempo real lo registra la
    /// API (<see cref="INotificationPusher"/>); si no hay ninguno, se usa uno que no hace nada.
    /// </summary>
    public static IServiceCollection AddNotificationsApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddNotificationsPersistence(configuration);

        services.TryAddSingleton<INotificationPusher, NullNotificationPusher>();
        services.AddScoped<INotificationPublisher, NotificationPublisher>();
        services.AddScoped<INotificationsService, NotificationsService>();
        return services;
    }
}
