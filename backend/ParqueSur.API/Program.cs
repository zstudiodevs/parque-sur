using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ParqueSur.API.Observability;
using ParqueSur.API.RateLimiting;
using ParqueSur.API.Realtime;
using ParqueSur.Billing.Application;
using ParqueSur.Members.Application;
using ParqueSur.Notifications.Application;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Schedule.Application;
using ParqueSur.Shared.Infrastructure.Persistence;
using ParqueSur.Sports.Application;
using ParqueSur.Users.Application;
using ParqueSur.Users.Application.Authentication;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API
{
    public class Program
    {
        private const string FrontendCorsPolicy = "Frontend";
        private const string HubsPath = "/api/hubs";

        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.AddObservability();

            // Add services to the container.
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            builder.Services.AddCors(options =>
                options.AddPolicy(FrontendCorsPolicy, policy =>
                    policy.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()));

            var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidIssuer = jwtOptions.Issuer,
                        ValidAudience = jwtOptions.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
                        NameClaimType = JwtRegisteredClaimNames.Email,
                        RoleClaimType = Roles.ClaimType,
                        ClockSkew = TimeSpan.FromSeconds(30),
                    };
                    // WebSockets y Server-Sent Events no permiten el header Authorization: el cliente de SignalR manda
                    // el token en el query string (solo se acepta en las rutas de los hubs)
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments(HubsPath))
                                context.Token = accessToken;
                            return Task.CompletedTask;
                        },
                    };
                });
            // El vencimiento del token se valida con el mismo reloj con que se emite (TimeProvider: inyectable en los tests)
            builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<TimeProvider>((options, timeProvider) =>
                {
                    options.TimeProvider = timeProvider;
                    options.TokenValidationParameters.LifetimeValidator = (notBefore, expires, _, parameters) =>
                    {
                        var now = timeProvider.GetUtcNow().UtcDateTime;
                        return (notBefore is null || notBefore.Value <= now.Add(parameters.ClockSkew))
                            && (expires is null || expires.Value >= now.Subtract(parameters.ClockSkew));
                    };
                });
            builder.Services.AddAuthorization(options =>
                options.AddPolicy(Policies.Staff, policy => policy.RequireRole(Policies.StaffRoles)));

            // Notificaciones en tiempo real: el usuario de cada conexión es el claim "sub"
            builder.Services.AddSignalR()
                .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
            builder.Services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();
            builder.Services.AddSingleton<INotificationPusher, SignalRNotificationPusher>();

            builder.Services.AddUsersApplication(builder.Configuration);
            builder.Services.AddSportsApplication(builder.Configuration);
            // Antes que Members, que publica notificaciones
            builder.Services.AddNotificationsApplication(builder.Configuration);
            builder.Services.AddMembersApplication(builder.Configuration);
            // Después de Members: usa IMembersDirectory
            builder.Services.AddScheduleApplication(builder.Configuration);
            // Después de Members: usa IMembershipFees
            builder.Services.AddBillingApplication(builder.Configuration);
            builder.Services.AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();
            // Errores no controlados como ProblemDetails (500), sin detalles internos fuera de Development
            builder.Services.AddProblemDetails();
            builder.Services.AddHealthChecks();
            // Límite de pedidos por IP en login, registro y recuperar la contraseña
            builder.Services.AddAuthRateLimiting(builder.Configuration);
            var contextTypes = DatabaseMigrator.DbContextTypes(builder.Services);

            var app = builder.Build();

            // Render no tiene un paso previo al despliegue para el Migrator: la API migra antes de atender pedidos y
            // de arrancar los procesos en segundo plano. Si falla, no arranca (y Render conserva la versión anterior).
            if (app.Configuration.GetValue<bool>(DatabaseMigrator.MigrateOnStartupKey))
                await DatabaseMigrator.MigrateAsync(
                    app.Services, contextTypes, app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("ParqueSur.API.Migrations"),
                    app.Lifetime.ApplicationStopping);

            // Configure the HTTP request pipeline.
            // Primero: CorrelationId e IP en todos los logs del request (también los de la autenticación)
            app.UseRequestContext();
            app.UseExceptionHandler();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseCors(FrontendCorsPolicy);
            // Después de CORS: el 429 lleva sus headers y el navegador puede leerlo
            app.UseRateLimiter();

            app.UseAuthentication();
            app.UseUserContext();
            app.UseAuthorization();

            app.MapHealthChecks(ObservabilityExtensions.HealthPath);
            app.MapControllers();
            // Con el access token vencido se corta la conexión: el cliente reconecta con uno nuevo
            app.MapHub<NotificationsHub>(NotificationsHub.Path, options => options.CloseOnAuthenticationExpiration = true);

            await app.RunAsync();
        }
    }
}
