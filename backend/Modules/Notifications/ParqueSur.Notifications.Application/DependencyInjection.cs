using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ParqueSur.Notifications.Application.Email;
using ParqueSur.Notifications.Application.Jobs;
using ParqueSur.Notifications.Application.Publishing;
using ParqueSur.Notifications.Application.Services;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Notifications.Persistence;
using ParqueSur.Shared.Infrastructure.Jobs;

namespace ParqueSur.Notifications.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registrar antes que los módulos que publican notificaciones (Members, Schedule) o mandan emails (Users). El envío
    /// en tiempo real lo registra la API (<see cref="INotificationPusher"/>); si no hay ninguno, se usa uno que no hace
    /// nada. El transporte de los emails sale de la sección <c>Email</c> (SMTP, carpeta de .eml o solo el log); los tests
    /// pueden registrar otro <see cref="IEmailTransport"/> antes.
    /// </summary>
    public static IServiceCollection AddNotificationsApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddNotificationsPersistence(configuration);

        services.TryAddSingleton<INotificationPusher, NullNotificationPusher>();
        services.AddScoped<INotificationPublisher, NotificationPublisher>();
        services.AddScoped<INotificationsService, NotificationsService>();
        services.AddRecurringJob<NotificationsCleanupJob>(configuration, NotificationsCleanupJob.Interval);

        var emailOptions = EmailOptions.Read(configuration);
        services.AddSingleton(emailOptions);
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<EmailQueue>());
        if (emailOptions.SmtpHost is not null || emailOptions.PickupDirectory is not null)
            services.TryAddSingleton<IEmailTransport, SmtpEmailTransport>();
        else
            services.TryAddSingleton<IEmailTransport, LogEmailTransport>();
        services.AddHostedService<EmailDispatcher>();
        return services;
    }
}
