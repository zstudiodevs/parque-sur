using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Members.Application.Services;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Persistence;

namespace ParqueSur.Members.Application;

public static class DependencyInjection
{
    /// <summary>Requiere el módulo Users registrado (usa su IUserDirectory).</summary>
    public static IServiceCollection AddMembersApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMembersPersistence(configuration);

        services.AddScoped<IPlansService, PlansService>();
        services.AddScoped<IMembershipsService, MembershipsService>();
        return services;
    }
}
