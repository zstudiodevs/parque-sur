using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Shared.Enums;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Sports.Contracts.Dtos;
using ParqueSur.Sports.Contracts.Repositories;

namespace ParqueSur.Sports.Persistence.Tests;

/// <summary>Base de los tests: vacía la base al empezar y resuelve cada operación en un scope (DbContext) nuevo.</summary>
public abstract class SportsTest(SportsDatabaseFixture fixture) : IAsyncLifetime
{
    protected SportsDatabaseFixture Fixture { get; } = fixture;

    /// <summary>Hoy en el club, según el reloj de la fixture (el mismo que usa el repositorio).</summary>
    protected DateOnly Today => Fixture.Clock.Today;

    public virtual async ValueTask InitializeAsync() => await Fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected Task<T> Repository<T>(Func<ISportsRepository, Task<T>> action) => Fixture.Run(action);

    protected Task Repository(Func<ISportsRepository, Task> action) => Fixture.Run(action);

    protected Task<T> Catalog<T>(Func<ISportsCatalog, Task<T>> action) => Fixture.Run(action);

    private protected async Task<T> Db<T>(Func<SportsDbContext, Task<T>> action)
    {
        await using var scope = Fixture.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<SportsDbContext>());
    }

    // --- Datos -----------------------------------------------------------------------------------

    protected Task<SportDto> CreateSport(string name = "Hockey") =>
        Repository(r => r.CreateSport(new CreateSportRequest(name), CancellationToken.None));

    protected Task<CategoryDto> AddCategory(
        Guid sportId, string name = "Sub 14", CategoryGender gender = CategoryGender.Female, int? minAge = 13, int? maxAge = 14) =>
        Repository(r => r.AddCategory(sportId, new SaveCategoryRequest(name, gender, minAge, maxAge), CancellationToken.None));

    protected Task<SportFeeDto> AddFee(Guid sportId, decimal amount, DateOnly validFrom) =>
        Repository(r => r.AddFee(sportId, new AddSportFeeRequest(amount, validFrom), CancellationToken.None));

    protected Task<SportDto> SetActive(Guid sportId, bool isActive) =>
        Repository(r => r.SetSportActive(sportId, isActive, CancellationToken.None));
}
