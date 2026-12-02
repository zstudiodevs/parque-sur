using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Testing;
using ParqueSur.Users.Persistence;
using ParqueSur.Users.Persistence.Tests;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(UsersDatabaseFixture))]
// Los tests comparten la base y la vacían al empezar: no pueden correr en paralelo
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace ParqueSur.Users.Persistence.Tests;

public class UsersDatabaseFixture() : DatabaseFixture(
    "Users",
    "\"Users\".\"PasswordResetTokens\"",
    "\"Users\".\"RefreshTokens\"",
    "\"Users\".\"AspNetUserRoles\"",
    "\"Users\".\"AspNetUserClaims\"",
    "\"Users\".\"AspNetUserLogins\"",
    "\"Users\".\"AspNetUserTokens\"",
    "\"Users\".\"AspNetUsers\"",
    "\"Users\".\"AspNetRoleClaims\"",
    "\"Users\".\"AspNetRoles\"")
{
    protected override void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddUsersPersistence(configuration);
}
