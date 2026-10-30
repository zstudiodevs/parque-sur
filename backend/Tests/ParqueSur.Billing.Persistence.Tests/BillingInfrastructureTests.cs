using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Testing;

namespace ParqueSur.Billing.Persistence.Tests;

/// <summary>Migraciones, esquema y registro de dependencias.</summary>
public class BillingInfrastructureTests(BillingDatabaseFixture fixture) : BillingTest(fixture)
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
        Assert.Equal(["Billing"], await Fixture.GetTableSchemas());

    [Fact]
    public void AddBillingPersistence_RegistersPublicServices()
    {
        using var scope = Fixture.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IBillingRepository>());
    }

    [Fact]
    public void AddBillingPersistence_WithoutConnectionString_Throws() =>
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddBillingPersistence(DatabaseFixture.CreateConfiguration(null)));
}
