using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Shared.Infrastructure.Persistence;

namespace ParqueSur.Notifications.Persistence;

public static class DependencyInjection
{
    private const string ConnectionStringName = "DefaultConnection";
    internal const string Schema = "Notifications";

    public static IServiceCollection AddNotificationsPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' not found.");

        services.AddSharedInfrastructure(configuration);
        services.AddDbContext<NotificationsDbContext>((sp, options) =>
            options.UsePostgres(connectionString, Schema, sp));

        services.AddScoped<INotificationsRepository, NotificationsRepository>();

        return services;
    }
}
