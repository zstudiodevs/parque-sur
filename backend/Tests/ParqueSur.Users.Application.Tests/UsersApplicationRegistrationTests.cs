using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Testing;
using ParqueSur.Users.Application.Authentication;
using ParqueSur.Users.Contracts.Services;

namespace ParqueSur.Users.Application.Tests;

/// <summary>Registro de dependencias (no conecta con la BD: resolver un servicio no abre conexiones).</summary>
public class UsersApplicationRegistrationTests
{
    private static ServiceProvider BuildProvider(string jwtKey)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(DatabaseFixture.CreateConfiguration(DatabaseFixture.BuildConnectionString("ParqueSur_NoSeUsa")))
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Key"] = jwtKey, ["Jwt:Issuer"] = "i", ["Jwt:Audience"] = "a" })
            .Build();
        ServiceCollection services = new();
        services.AddLogging();
        // Lo registra Notifications (en la API, después)
        services.AddSingleton(NSubstitute.Substitute.For<IEmailSender>());
        services.AddUsersApplication(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddUsersApplication_RegistersServices()
    {
        using var provider = BuildProvider(new string('k', JwtOptions.KeyMinLength));
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IAuthService>());
        Assert.NotNull(scope.ServiceProvider.GetService<IUsersService>());
        Assert.NotNull(scope.ServiceProvider.GetService<IStaffService>());
        Assert.NotNull(provider.GetService<JwtTokenGenerator>());
    }

    [Fact]
    public void AddUsersApplication_BindsJwtOptions()
    {
        using var provider = BuildProvider(new string('k', JwtOptions.KeyMinLength));

        var options = provider.GetRequiredService<IOptions<JwtOptions>>().Value;

        Assert.Equal(("i", "a", 15, 7), (options.Issuer, options.Audience, options.AccessTokenExpirationMinutes, options.RefreshTokenExpirationDays));
    }

    [Fact]
    public void AddUsersApplication_ShortJwtKey_FailsValidation()
    {
        using var provider = BuildProvider(new string('k', JwtOptions.KeyMinLength - 1));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<JwtOptions>>().Value);
    }
}
