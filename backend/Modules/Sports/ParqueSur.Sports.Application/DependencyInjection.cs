using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Sports.Application.Services;
using ParqueSur.Sports.Contracts.Services;
using ParqueSur.Sports.Persistence;

namespace ParqueSur.Sports.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddSportsApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSportsPersistence(configuration);

        services.AddScoped<ISportsService, SportsService>();
        return services;
    }
}
