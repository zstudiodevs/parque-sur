using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Shared.Infrastructure.Persistence;
using ParqueSur.Users.Contracts.Directory;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Constants;
using ParqueSur.Users.Domain.Entities;
using ParqueSur.Users.Persistence.Identity;
using ParqueSur.Users.Persistence.Seeding;

namespace ParqueSur.Users.Persistence;

public static class DependencyInjection
{
    private const string ConnectionStringName = "DefaultConnection";
    private const string Schema = "Users";

    public static IServiceCollection AddUsersPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' not found.");

        services.AddSharedInfrastructure(configuration);
        services.AddDbContext<UsersDbContext>((sp, options) =>
            options.UsePostgres(connectionString, Schema, sp));

        services.AddIdentityCore<User>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = UserConstants.PasswordMinLength;
            // Los requisitos de letras, números y símbolos los valida ClubPasswordValidator: los de Identity
            // tomaban la "ñ" como símbolo
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            // Bloqueo temporal de la cuenta tras varias contraseñas incorrectas seguidas (AuthRepository)
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = LockoutConstants.MaxFailedAttempts;
            options.Lockout.DefaultLockoutTimeSpan = LockoutConstants.Duration;
        })
            .AddPasswordValidator<ClubPasswordValidator>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<UsersDbContext>();

        services.AddScoped<IUsersRepository, UsersRepository>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();
        services.AddScoped<IUserDirectory, UserDirectory>();

        services.AddHostedService<IdentitySeeder>();

        return services;
    }
}