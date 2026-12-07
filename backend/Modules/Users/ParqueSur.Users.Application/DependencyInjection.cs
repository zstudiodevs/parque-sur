using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Users.Application.Authentication;
using ParqueSur.Users.Application.Services;
using ParqueSur.Users.Contracts.Services;
using ParqueSur.Users.Persistence;

namespace ParqueSur.Users.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddUsersApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddUsersPersistence(configuration);

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => o.Key.Length >= JwtOptions.KeyMinLength, $"Jwt:Key must be at least {JwtOptions.KeyMinLength} characters long.")
            .ValidateOnStart();
        services.AddSingleton<JwtTokenGenerator>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUsersService, UsersService>();
        services.AddScoped<IStaffService, StaffService>();
        return services;
    }
}
