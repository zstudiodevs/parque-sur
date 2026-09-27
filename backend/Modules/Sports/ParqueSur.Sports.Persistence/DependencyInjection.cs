using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Sports.Contracts.Repositories;

namespace ParqueSur.Sports.Persistence;

public static class DependencyInjection
{
    private const string ConnectionStringName = "DefaultConnection";
    internal const string Schema = "Sports";

    public static IServiceCollection AddSportsPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' not found.");

        services.AddSharedInfrastructure(configuration);
        services.AddDbContext<SportsDbContext>((sp, options) =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", Schema))
                .AddInterceptors(sp.GetRequiredService<AuditTimestampsInterceptor>()));

        services.AddScoped<ISportsRepository, SportsRepository>();
        services.AddScoped<ISportsCatalog, SportsCatalog>();

        return services;
    }
}
