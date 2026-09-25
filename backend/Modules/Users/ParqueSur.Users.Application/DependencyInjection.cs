using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Users.Application.Services;
using ParqueSur.Users.Contracts.Services;
using ParqueSur.Users.Persistence;

namespace ParqueSur.Users.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddUsersApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddUsersPersistence(configuration);
        services.AddScoped<IUsersService, UsersService>();
        return services;
    }
}
