using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Shared.Infrastructure.Persistence;

namespace ParqueSur.Billing.Persistence;

public static class DependencyInjection
{
    private const string ConnectionStringName = "DefaultConnection";
    internal const string Schema = "Billing";

    public static IServiceCollection AddBillingPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' not found.");

        services.AddSharedInfrastructure(configuration);
        services.AddDbContext<BillingDbContext>((sp, options) =>
            options.UsePostgres(connectionString, Schema, sp));

        services.AddScoped<IBillingRepository, BillingRepository>();

        return services;
    }
}
