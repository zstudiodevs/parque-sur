using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Persistence.Extensions;

namespace ParqueSur.Users.Persistence.Seeding;

/// <summary>
/// Al arrancar crea los roles de <see cref="Roles.All"/> que falten. Es idempotente; un fallo
/// (p. ej. BD no disponible) se registra y no detiene la API. Los roles los asigna un Admin desde la API
/// (<c>/api/Staff</c>); el primer Admin, con <c>sql/assign-roles.sql</c>.
/// </summary>
internal class IdentitySeeder(
    IServiceScopeFactory scopeFactory,
    ILogger<IdentitySeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            foreach (var role in Roles.All)
            {
                if (await roleManager.RoleExistsAsync(role))
                    continue;

                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                logger.LogRoleCreated(role);
            }
        }
        catch (Exception ex)
        {
            logger.LogIdentitySeedFailed(ex);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
