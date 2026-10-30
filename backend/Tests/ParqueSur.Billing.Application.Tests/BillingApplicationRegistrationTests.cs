using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using ParqueSur.Billing.Contracts.Services;
using ParqueSur.Billing.Application.Notifications;
using ParqueSur.Members.Contracts.Billing;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Billing.Application.Tests;

/// <summary>Registro de dependencias (no conecta con la BD: resolver un servicio no abre conexiones).</summary>
public class BillingApplicationRegistrationTests
{
    [Fact]
    public void AddBillingApplication_RegistersServices()
    {
        ServiceCollection services = new();
        services.AddLogging();
        // Los aportan los módulos Users, Members y Notifications
        services.AddScoped(_ => Substitute.For<IUserDirectory>());
        services.AddScoped(_ => Substitute.For<IMembershipFees>());
        services.AddScoped(_ => Substitute.For<INotificationPublisher>());
        services.AddBillingApplication(DatabaseFixture.CreateConfiguration(DatabaseFixture.BuildConnectionString("ParqueSur_NoSeUsa")));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IBillingService>());
    }
}

public class BillingTextsTests
{
    [Theory]
    [InlineData(0, "$ 0")]
    [InlineData(1500, "$ 1.500")]
    [InlineData(1234567.5, "$ 1.234.567,50")]
    public void Money_InPesosWithDecimalsOnlyIfNeeded(decimal amount, string expected) =>
        Assert.Equal(expected, BillingTexts.Money(amount));

    [Theory]
    [InlineData("2026-10", "octubre")]
    [InlineData("2025-12", "diciembre 2025")]
    [InlineData("raro", "raro")]
    public void Month_InSpanish_WithTheYearIfItIsAnother(string month, string expected) =>
        Assert.Equal(expected, BillingTexts.Month(month, 2026));
}
