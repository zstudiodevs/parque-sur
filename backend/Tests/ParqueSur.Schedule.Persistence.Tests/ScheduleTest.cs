using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Repositories;

namespace ParqueSur.Schedule.Persistence.Tests;

/// <summary>Base de los tests: vacía la base al empezar y resuelve cada operación en un scope (DbContext) nuevo.</summary>
public abstract class ScheduleTest(ScheduleDatabaseFixture fixture) : IAsyncLifetime
{
    protected static readonly CancellationToken Ct = CancellationToken.None;
    protected static readonly Guid CoachId = Guid.NewGuid();

    protected ScheduleDatabaseFixture Fixture { get; } = fixture;

    public virtual async ValueTask InitializeAsync() => await Fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected Task<T> Matches<T>(Func<IMatchesRepository, Task<T>> action) => Fixture.Run(action);

    protected Task Matches(Func<IMatchesRepository, Task> action) => Fixture.Run(action);

    private protected async Task<T> Db<T>(Func<ScheduleDbContext, Task<T>> action)
    {
        await using var scope = Fixture.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<ScheduleDbContext>());
    }

    protected MatchDetails Details(int inDays = 7, string opponent = "Club Atlético") =>
        new(Fixture.Clock.UtcNow.AddDays(inDays), Fixture.Clock.UtcNow.AddDays(inDays).AddHours(-1), opponent, true, "Cancha 1", null);

    protected Task<MatchDataDto> CreateMatch(Guid? categoryId = null, int inDays = 7, params Guid[] called) =>
        Matches(r => r.Create(Guid.NewGuid(), categoryId ?? Guid.NewGuid(), Details(inDays), called, CoachId, Ct));
}
