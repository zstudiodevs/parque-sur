using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ParqueSur.API;
using ParqueSur.API.RateLimiting;
using ParqueSur.API.Tests;
using ParqueSur.Billing.Persistence;
using ParqueSur.Members.Persistence;
using ParqueSur.Notifications.Contracts.Channels;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Notifications.Contracts.WhatsApp;
using ParqueSur.Notifications.Persistence;
using ParqueSur.Schedule.Persistence;
using ParqueSur.Shared.Infrastructure.Jobs;
using ParqueSur.Shared.Infrastructure.Persistence;
using ParqueSur.Sports.Persistence;
using ParqueSur.Testing;
using ParqueSur.Users.Persistence;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(ApiFixture))]
// Los tests comparten la base y la vacían al empezar: no pueden correr en paralelo
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace ParqueSur.API.Tests;

/// <summary>
/// La API real (<see cref="Program"/>) sobre una base de test con todos los módulos migrados (<c>ParqueSur_Tests_Api</c>).
/// Corre en el entorno <c>Testing</c>: no carga user-secrets ni <c>appsettings.Development.json</c>, así que la base de
/// desarrollo no se toca; la connection string, la clave JWT y los orígenes de CORS los pone la fixture.
/// </summary>
public class ApiFixture() : DatabaseFixture(
    "Api",
    "\"Billing\".\"PaymentAllocations\"",
    "\"Billing\".\"Payments\"",
    "\"Billing\".\"ChargeLines\"",
    "\"Billing\".\"Charges\"",
    "\"Billing\".\"Periods\"",
    "\"Schedule\".\"SportEventResponses\"",
    "\"Schedule\".\"SportEventCategories\"",
    "\"Schedule\".\"SportEvents\"",
    "\"Schedule\".\"TrainingCancellations\"",
    "\"Schedule\".\"TrainingSlots\"",
    "\"Schedule\".\"MatchCallups\"",
    "\"Schedule\".\"Matches\"",
    "\"Notifications\".\"Notifications\"",
    "\"Members\".\"SportCommitteeAssignments\"",
    "\"Members\".\"CoachAssignments\"",
    "\"Members\".\"Enrollments\"",
    "\"Members\".\"Members\"",
    "\"Members\".\"Memberships\"",
    "\"Members\".\"PlanFees\"",
    "\"Members\".\"Plans\"",
    "\"Sports\".\"SportFees\"",
    "\"Sports\".\"Categories\"",
    "\"Sports\".\"Sports\"",
    "\"Users\".\"PasswordResetTokens\"",
    "\"Users\".\"RefreshTokens\"",
    "\"Users\".\"AspNetUserRoles\"",
    "\"Users\".\"AspNetUserClaims\"",
    "\"Users\".\"AspNetUserLogins\"",
    "\"Users\".\"AspNetUserTokens\"",
    "\"Users\".\"AspNetUsers\"")
    // Los roles no se borran: los crea IdentitySeeder al arrancar la API
{
    public const string JwtKey = "clave-de-los-tests-de-la-api-de-mas-de-32-caracteres";
    public const string JwtIssuer = "ParqueSur.API";
    public const string JwtAudience = "ParqueSur.Frontend";
    public const string AllowedOrigin = "http://localhost:4200";

    private WebApplicationFactory<Program>? factory;

    /// <summary>Logs de la API con sus scopes (CorrelationId, ClientIp, UserId).</summary>
    public LogCapture Logs { get; } = new();

    /// <summary>Los emails que manda la API (en lugar de SMTP).</summary>
    public EmailCapture Emails { get; } = new();

    /// <summary>Los mensajes de WhatsApp que manda la API (en lugar de Meta o la carpeta).</summary>
    public WhatsAppCapture WhatsApp { get; } = new();

    public WebApplicationFactory<Program> Factory => factory ?? throw new InvalidOperationException("The fixture is not initialized.");

    protected override void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddUsersPersistence(configuration);
        services.AddSportsPersistence(configuration);
        services.AddMembersPersistence(configuration);
        services.AddNotificationsPersistence(configuration);
        services.AddSchedulePersistence(configuration);
        services.AddBillingPersistence(configuration);
    }

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();

        // UseSetting (y no ConfigureAppConfiguration): Program.cs lee Jwt antes de builder.Build()
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:DefaultConnection", ConnectionString)
            .UseSetting("Jwt:Key", JwtKey)
            .UseSetting("Cors:AllowedOrigins:0", AllowedOrigin)
            // Los procesos periódicos (recordatorios, limpieza) no corren solos: se prueban llamando al job
            .UseSetting(RecurringJobExtensions.EnabledKey, "false")
            // Los tests hacen cientos de logins desde la misma "IP": el límite se prueba aparte (RateLimitingTests)
            .UseSetting($"{RateLimitingOptions.SectionName}:{nameof(RateLimitingOptions.Enabled)}", "false")
            // La base ya está migrada: no cambia nada, pero recorre el arranque de producción (Render)
            .UseSetting(DatabaseMigrator.MigrateOnStartupKey, "true")
            // Los avisos salen por todos los canales, capturados (apagados es la configuración por defecto)
            .UseSetting(NotificationChannels.EmailKey, "true")
            .UseSetting(NotificationChannels.WhatsAppKey, "true")
            // El mismo reloj que la fixture: emisión y validación de tokens, vigencias y panel en una fecha fija
            .ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(Clock.Time);
                services.AddSingleton<ILoggerProvider>(Logs);
                services.AddSingleton<IEmailTransport>(Emails);
                services.AddSingleton<IWhatsAppTransport>(WhatsApp);
            }));

        // Arranca el host: valida las opciones y ejecuta IdentitySeeder (crea los roles)
        factory.CreateClient().Dispose();
    }

    public override async ValueTask DisposeAsync()
    {
        if (factory is not null)
            await factory.DisposeAsync();
        await base.DisposeAsync();
    }
}
