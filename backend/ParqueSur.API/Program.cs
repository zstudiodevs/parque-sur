using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ParqueSur.API.Observability;
using ParqueSur.Members.Application;
using ParqueSur.Sports.Application;
using ParqueSur.Users.Application;
using ParqueSur.Users.Application.Authentication;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API
{
    public class Program
    {
        private const string FrontendCorsPolicy = "Frontend";

        public static void Main(string[] args)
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
            builder.Services.AddAuthorization();

            builder.Services.AddUsersApplication(builder.Configuration);
            builder.Services.AddSportsApplication(builder.Configuration);
            builder.Services.AddMembersApplication(builder.Configuration);
            builder.Services.AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();
            // Errores no controlados como ProblemDetails (500), sin detalles internos fuera de Development
            builder.Services.AddProblemDetails();
            builder.Services.AddHealthChecks();

            var app = builder.Build();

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

            app.UseAuthentication();
            app.UseUserContext();
            app.UseAuthorization();

            app.MapHealthChecks(ObservabilityExtensions.HealthPath);
            app.MapControllers();

            app.Run();
        }
    }
}
