using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ParqueSur.Shared.Enums;
using ParqueSur.Users.Contracts.Directory;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Entities;
using ParqueSur.Users.Persistence.Seeding;

namespace ParqueSur.Users.Persistence.Tests;

/// <summary>Base de los tests: vacía la base al empezar y resuelve cada operación en un scope (DbContext) nuevo.</summary>
public abstract class UsersTest(UsersDatabaseFixture fixture) : IAsyncLifetime
{
    /// <summary>Cumple las reglas por defecto de Identity (mayúscula, minúscula, dígito y símbolo) y el largo mínimo.</summary>
    protected const string Password = "Secreta123!";

    protected UsersDatabaseFixture Fixture { get; } = fixture;

    public virtual async ValueTask InitializeAsync() => await Fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected Task<T> Users<T>(Func<IUsersRepository, Task<T>> action) => Fixture.Run(action);

    protected Task<T> Auth<T>(Func<IAuthRepository, Task<T>> action) => Fixture.Run(action);

    protected Task Auth(Func<IAuthRepository, Task> action) => Fixture.Run(action);

    protected Task<T> Directory<T>(Func<IUserDirectory, Task<T>> action) => Fixture.Run(action);

    private protected async Task<T> Db<T>(Func<UsersDbContext, Task<T>> action)
    {
        await using var scope = Fixture.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<UsersDbContext>());
    }

    private protected async Task<T> Identity<T>(Func<UserManager<User>, Task<T>> action)
    {
        await using var scope = Fixture.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<UserManager<User>>());
    }

    // --- Datos -----------------------------------------------------------------------------------

    protected static CreateUserRequest NewUser(
        string email = "juana@parquesur.test", string firstName = "Juana", string lastName = "Pérez", string password = Password) =>
        new(firstName, lastName, "Av. Siempre Viva", "742", null, "Rosario", new DateOnly(1990, 5, 20), Gender.Female, email, "+5491123456789", password, AcceptPrivacyPolicy: true);

    protected Task<Guid> CreateUser(
        string email = "juana@parquesur.test", string firstName = "Juana", string lastName = "Pérez", string password = Password) =>
        Users(r => r.CreateUser(NewUser(email, firstName, lastName, password), CancellationToken.None));

    /// <summary>Borrado lógico, como lo haría la API: <c>Delete()</c> + <c>UpdateAsync</c>.</summary>
    protected Task DeleteUser(Guid userId) =>
        Identity(async userManager =>
        {
            var user = await userManager.FindByIdAsync(userId.ToString());
            user!.Delete(Fixture.Clock.UtcNow);
            return await userManager.UpdateAsync(user);
        });

    /// <summary>Ejecuta el <see cref="IdentitySeeder"/> registrado (crea los roles que falten).</summary>
    protected Task SeedRoles() =>
        Fixture.Services.GetServices<IHostedService>().OfType<IdentitySeeder>().Single().StartAsync(CancellationToken.None);
}
