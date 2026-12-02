using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Sports.Contracts.Repositories;
using ParqueSur.Testing;

namespace ParqueSur.Sports.Persistence.Tests;

/// <summary>Migraciones, esquema y registro de dependencias del módulo.</summary>
public class SportsInfrastructureTests(SportsDatabaseFixture fixture) : SportsTest(fixture)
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
    public async Task UniqueNames_AreCaseInsensitiveText()
    {
        // citext: la migración crea la extensión y los nombres únicos no distinguen mayúsculas (como en SQL Server)
        var columns = await Fixture.RunContext(context => context.Database
            .SqlQueryRaw<string>(
                "SELECT table_name || '.' || column_name AS \"Value\" FROM information_schema.columns WHERE udt_name = 'citext' ORDER BY 1")
            .ToListAsync());

        Assert.Equal(["Categories.Name", "Sports.Name"], columns);
    }

    [Fact]
    public async Task Tables_LiveInModuleSchema() =>
        Assert.Equal(["Sports"], await Fixture.GetTableSchemas());

    [Fact]
    public void AddSportsPersistence_RegistersPublicServices()
    {
        using var scope = Fixture.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<ISportsRepository>());
        Assert.NotNull(scope.ServiceProvider.GetService<ISportsCatalog>());
    }

    [Fact]
    public void AddSportsPersistence_WithoutConnectionString_Throws() =>
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddSportsPersistence(DatabaseFixture.CreateConfiguration(null)));
}
