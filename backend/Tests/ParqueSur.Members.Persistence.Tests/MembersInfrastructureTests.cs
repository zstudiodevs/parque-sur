using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Testing;

namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Migraciones, esquema (incluida la secuencia de números de socio) y registro de dependencias.</summary>
public class MembersInfrastructureTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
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
        Assert.Equal(["Members"], await Fixture.GetTableSchemas());

    [Fact]
    public async Task MemberNumberSequence_ExistsInModuleSchema()
    {
        var sequences = await Fixture.RunContext(context => context.Database
            .SqlQueryRaw<string>(
                "SELECT sequence_schema || '.' || sequence_name AS \"Value\" FROM information_schema.sequences")
            .ToListAsync());

        Assert.Equal([$"Members.{MembersDbContext.MemberNumberSequence}"], sequences);
    }

    [Fact]
    public async Task PlanName_IsCaseInsensitiveText()
    {
        // citext: la migración crea la extensión y el nombre único del plan no distingue mayúsculas
        var columns = await Fixture.RunContext(context => context.Database
            .SqlQueryRaw<string>(
                "SELECT table_name || '.' || column_name AS \"Value\" FROM information_schema.columns WHERE udt_name = 'citext'")
            .ToListAsync());

        Assert.Equal(["Plans.Name"], columns);
    }

    [Fact]
    public void AddMembersPersistence_RegistersPublicServices()
    {
        using var scope = Fixture.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IPlansRepository>());
        Assert.NotNull(scope.ServiceProvider.GetService<IMembershipsRepository>());
        Assert.NotNull(scope.ServiceProvider.GetService<ICoachesRepository>());
    }

    [Fact]
    public void AddMembersPersistence_WithoutConnectionString_Throws() =>
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddMembersPersistence(DatabaseFixture.CreateConfiguration(null)));
}
