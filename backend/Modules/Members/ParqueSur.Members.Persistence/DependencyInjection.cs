using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Members.Contracts.Repositories;

namespace ParqueSur.Members.Persistence;

public static class DependencyInjection
{
    private const string ConnectionStringName = "DefaultConnection";
    internal const string Schema = "Members";

    public static IServiceCollection AddMembersPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' not found.");

        services.AddSharedInfrastructure(configuration);
        services.AddDbContext<MembersDbContext>((sp, options) =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", Schema))
                .AddInterceptors(sp.GetRequiredService<AuditTimestampsInterceptor>()));

        services.AddScoped<IPlansRepository, PlansRepository>();
        services.AddScoped<IMembershipsRepository, MembershipsRepository>();
        services.AddScoped<ICoachesRepository, CoachesRepository>();
        // Lectura para otros módulos (Schedule)
        services.AddScoped<IMembersDirectory, MembersDirectory>();

        return services;
    }
}
