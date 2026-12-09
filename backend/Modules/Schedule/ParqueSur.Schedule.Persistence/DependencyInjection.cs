using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Shared.Infrastructure.Persistence;

namespace ParqueSur.Schedule.Persistence;

public static class DependencyInjection
{
    private const string ConnectionStringName = "DefaultConnection";
    internal const string Schema = "Schedule";

    public static IServiceCollection AddSchedulePersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' not found.");

        services.AddSharedInfrastructure(configuration);
        services.AddDbContext<ScheduleDbContext>((sp, options) =>
            options.UsePostgres(connectionString, Schema, sp));

        services.AddScoped<IMatchesRepository, MatchesRepository>();
        services.AddScoped<ITrainingsRepository, TrainingsRepository>();
        services.AddScoped<ISportEventsRepository, SportEventsRepository>();

        return services;
    }
}
