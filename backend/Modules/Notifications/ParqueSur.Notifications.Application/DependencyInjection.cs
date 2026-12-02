using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ParqueSur.Notifications.Application.Email;
using ParqueSur.Notifications.Application.Jobs;
using ParqueSur.Notifications.Application.Publishing;
using ParqueSur.Notifications.Application.Services;
using ParqueSur.Notifications.Application.WhatsApp;
using ParqueSur.Notifications.Contracts.Channels;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Notifications.Contracts.WhatsApp;
using ParqueSur.Notifications.Persistence;
using ParqueSur.Shared.Infrastructure.Jobs;

namespace ParqueSur.Notifications.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registrar antes que los módulos que publican notificaciones (Members, Schedule, Billing) o mandan emails (Users). El
    /// envío en tiempo real lo registra la API (<see cref="INotificationPusher"/>); si no hay ninguno, se usa uno que no
    /// hace nada. Los avisos salen además por email y WhatsApp solo con esos canales activos (<see cref="NotificationChannels"/>).
    /// El transporte de los emails sale de la sección <c>Email</c> (Brevo, SMTP, carpeta de .eml o solo el log) y el de WhatsApp
    /// de <c>WhatsApp</c> (carpeta o solo el log); los tests pueden registrar otro transporte antes.
    /// </summary>
    public static IServiceCollection AddNotificationsApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddNotificationsPersistence(configuration);

        services.TryAddSingleton<INotificationPusher, NullNotificationPusher>();
        services.AddScoped<INotificationPublisher, NotificationPublisher>();
        services.AddScoped<INotificationsService, NotificationsService>();
        services.AddRecurringJob<NotificationsCleanupJob>(configuration, NotificationsCleanupJob.Interval);

        var channels = ReadChannels(configuration);
        services.AddSingleton(channels);

        // El email se registra siempre: además de los avisos (si el canal está activo) manda el de recuperar la contraseña
        var emailOptions = EmailOptions.Read(configuration);
        services.AddSingleton(emailOptions);
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<EmailQueue>());
        if (emailOptions.UsesBrevo)
        {
            services.AddHttpClient(BrevoEmailTransport.HttpClientName, client =>
            {
                client.BaseAddress = BrevoEmailTransport.BaseAddress;
                client.Timeout = TimeSpan.FromSeconds(30);
            });
            services.TryAddSingleton<IEmailTransport, BrevoEmailTransport>();
        }
        else if (emailOptions.SmtpHost is not null || emailOptions.PickupDirectory is not null)
            services.TryAddSingleton<IEmailTransport, SmtpEmailTransport>();
        else
            services.TryAddSingleton<IEmailTransport, LogEmailTransport>();
        services.AddHostedService<EmailDispatcher>();

        // WhatsApp solo manda avisos: con el canal apagado nadie encola, así que no hace falta el proceso que envía
        services.AddSingleton<WhatsAppQueue>();
        if (channels.WhatsApp)
        {
            var whatsAppOptions = WhatsAppOptions.Read(configuration);
            services.AddSingleton(whatsAppOptions);
            if (whatsAppOptions.PickupDirectory is not null)
                services.TryAddSingleton<IWhatsAppTransport, FileWhatsAppTransport>();
            else
                services.TryAddSingleton<IWhatsAppTransport, LogWhatsAppTransport>();
            services.AddHostedService<WhatsAppDispatcher>();
        }
        return services;
    }

    /// <summary>Canales de los avisos además de la app: apagados salvo que la configuración los active.</summary>
    internal static NotificationChannels ReadChannels(IConfiguration configuration) => new(
        bool.TryParse(configuration[NotificationChannels.EmailKey], out var email) && email,
        bool.TryParse(configuration[NotificationChannels.WhatsAppKey], out var whatsApp) && whatsApp);
}
