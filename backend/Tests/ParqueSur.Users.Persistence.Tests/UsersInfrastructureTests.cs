using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Directory;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Entities;
using ParqueSur.Users.Persistence.Seeding;

namespace ParqueSur.Users.Persistence.Tests;

/// <summary>Migraciones, esquema, registro de dependencias y siembra de roles.</summary>
public class UsersInfrastructureTests(UsersDatabaseFixture fixture) : UsersTest(fixture)
{
    [Fact]
    public async Task Migrations_AreAllApplied()
    {
        var (all, pending) = await Fixture.RunContext(async context =>
            (context.Database.GetMigrations().ToList(), (await context.Database.GetPendingMigrationsAsync()).ToList()));

        Assert.NotEmpty(all);
        Assert.Empty(pending);
    }

    [Fact]
    public async Task Model_HasNoChangesWithoutMigration() =>
        Assert.False(await Fixture.RunContext(context => Task.FromResult(context.Database.HasPendingModelChanges())));

    [Fact]
    public async Task Tables_LiveInModuleSchema() =>
        Assert.Equal(["Users"], await Fixture.GetTableSchemas());

    [Fact]
    public void AddUsersPersistence_RegistersPublicServices()
    {
        using var scope = Fixture.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IUsersRepository>());
        Assert.NotNull(scope.ServiceProvider.GetService<IAuthRepository>());
        Assert.NotNull(scope.ServiceProvider.GetService<IUserDirectory>());
        Assert.NotNull(scope.ServiceProvider.GetService<UserManager<User>>());
        Assert.Single(Fixture.Services.GetServices<IHostedService>().OfType<IdentitySeeder>());
    }

    [Fact]
    public void AddUsersPersistence_WithoutConnectionString_Throws() =>
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddUsersPersistence(DatabaseFixture.CreateConfiguration(null)));

    // --- IdentitySeeder --------------------------------------------------------------------------

    [Fact]
    public async Task Seeder_CreatesAllRoles()
    {
        await SeedRoles();

        var roles = await Db(db => db.Roles.Select(r => r.Name).ToListAsync());
        Assert.Equal(Roles.All.Order(), roles.Order());
    }

    [Fact]
    public async Task Seeder_IsIdempotent()
    {
        await SeedRoles();
        await SeedRoles();

        Assert.Equal(Roles.All.Count, await Db(db => db.Roles.CountAsync()));
    }

    [Fact]
    public async Task Seeder_WithUnreachableDatabase_DoesNotThrow()
    {
        var connectionString = new SqlConnectionStringBuilder
        {
            DataSource = "tcp:127.0.0.1,1",
            InitialCatalog = "ParqueSur_Unreachable",
            IntegratedSecurity = true,
            ConnectTimeout = 1,
            ConnectRetryCount = 0,
        }.ConnectionString;
        ServiceCollection services = new();
        services.AddLogging();
        services.AddUsersPersistence(DatabaseFixture.CreateConfiguration(connectionString));
        await using var provider = services.BuildServiceProvider();
        var seeder = provider.GetServices<IHostedService>().OfType<IdentitySeeder>().Single();

        var exception = await Record.ExceptionAsync(() => seeder.StartAsync(CancellationToken.None));

        Assert.Null(exception);
    }
}
