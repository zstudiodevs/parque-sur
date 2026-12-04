using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using ParqueSur.Members.Application.Services;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Members.Application.Tests;

/// <summary>Registro de dependencias (no conecta con la BD: resolver un servicio no abre conexiones).</summary>
public class MembersApplicationRegistrationTests
{
    [Fact]
    public void AddMembersApplication_RegistersServices()
    {
        ServiceCollection services = new();
        services.AddLogging();
        // Los aportan los módulos Users, Sports y Notifications
        services.AddScoped(_ => Substitute.For<IUserDirectory>());
        services.AddScoped(_ => Substitute.For<ISportsCatalog>());
        services.AddScoped(_ => Substitute.For<INotificationPublisher>());
        services.AddMembersApplication(DatabaseFixture.CreateConfiguration(DatabaseFixture.BuildConnectionString("ParqueSur_NoSeUsa")));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IPlansService>());
        Assert.NotNull(scope.ServiceProvider.GetService<IMembershipsService>());
        Assert.NotNull(scope.ServiceProvider.GetService<IEnrollmentsService>());
        Assert.NotNull(scope.ServiceProvider.GetService<ICoachesService>());
        Assert.NotNull(scope.ServiceProvider.GetService<ICommitteesService>());
        Assert.NotNull(scope.ServiceProvider.GetService<Contracts.Billing.IMembershipFees>());
        Assert.NotNull(scope.ServiceProvider.GetService<MembershipEnricher>());
    }
}
