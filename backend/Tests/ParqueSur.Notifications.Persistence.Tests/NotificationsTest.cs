using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Repositories;

namespace ParqueSur.Notifications.Persistence.Tests;

/// <summary>Base de los tests: vacía la base al empezar y resuelve cada operación en un scope (DbContext) nuevo.</summary>
public abstract class NotificationsTest(NotificationsDatabaseFixture fixture) : IAsyncLifetime
{
    protected static readonly CancellationToken Ct = CancellationToken.None;

    protected NotificationsDatabaseFixture Fixture { get; } = fixture;

    public virtual async ValueTask InitializeAsync() => await Fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected Task<T> Notifications<T>(Func<INotificationsRepository, Task<T>> action) => Fixture.Run(action);

    private protected async Task<T> Db<T>(Func<NotificationsDbContext, Task<T>> action)
    {
        await using var scope = Fixture.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<NotificationsDbContext>());
    }

    protected static NewNotification New(
        Guid userId, string title = "Tu afiliación fue aprobada", NotificationType type = NotificationType.MembershipApproved) =>
        new(userId, type, title, "Ya eres socio de Parque Sur.", "/membership");

    /// <summary>Guarda una notificación por título, en ese orden y en guardados distintos (instantes distintos).</summary>
    protected async Task<IReadOnlyList<NotificationDto>> Add(Guid userId, params string[] titles)
    {
        List<NotificationDto> saved = [];
        foreach (var title in titles)
            saved.AddRange(await Notifications(r => r.Add([New(userId, title)], Ct)));
        return saved;
    }
}
