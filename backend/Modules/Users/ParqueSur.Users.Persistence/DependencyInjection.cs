using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Users.Contracts.Directory;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Constants;
using ParqueSur.Users.Domain.Entities;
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
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", Schema))
                .AddInterceptors(sp.GetRequiredService<AuditTimestampsInterceptor>()));

        services.AddIdentityCore<User>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = UserConstants.PasswordMinLength;
        })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<UsersDbContext>();

        services.AddScoped<IUsersRepository, UsersRepository>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IUserDirectory, UserDirectory>();

        services.AddHostedService<IdentitySeeder>();

        return services;
    }
}