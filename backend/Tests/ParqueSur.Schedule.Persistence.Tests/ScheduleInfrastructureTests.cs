using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Testing;

namespace ParqueSur.Schedule.Persistence.Tests;

/// <summary>Migraciones, esquema y registro de dependencias.</summary>
public class ScheduleInfrastructureTests(ScheduleDatabaseFixture fixture) : ScheduleTest(fixture)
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
        Assert.Equal(["Schedule"], await Fixture.GetTableSchemas());

    [Fact]
    public void AddSchedulePersistence_RegistersPublicServices()
    {
        using var scope = Fixture.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IMatchesRepository>());
    }

    [Fact]
    public void AddSchedulePersistence_WithoutConnectionString_Throws() =>
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddSchedulePersistence(DatabaseFixture.CreateConfiguration(null)));
}
