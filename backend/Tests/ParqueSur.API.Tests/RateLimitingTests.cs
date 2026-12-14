using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using ParqueSur.API.RateLimiting;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.API.Tests;

/// <summary>
/// Límite de pedidos por IP de login, registro y recuperar la contraseña. La fixture lo apaga: acá se levanta otra API
/// con el límite encendido y valores bajos (en el TestServer todos los pedidos llegan sin IP, la misma partición).
/// </summary>
public class RateLimitingTests(ApiFixture fixture) : ApiTest(fixture)
{
    private const int Limit = 2;

    private readonly WebApplicationFactory<Program> limited = fixture.Factory.WithWebHostBuilder(builder => builder
        .UseSetting("RateLimiting:Enabled", "true")
        .UseSetting("RateLimiting:Login:PermitLimit", $"{Limit}")
        .UseSetting("RateLimiting:Login:Window", "01:00:00")
        .UseSetting("RateLimiting:Register:PermitLimit", $"{Limit}")
        .UseSetting("RateLimiting:Register:Window", "01:00:00")
        .UseSetting("RateLimiting:ForgotPassword:PermitLimit", $"{Limit}")
        .UseSetting("RateLimiting:ForgotPassword:Window", "01:00:00")
        // Sin la LogCapture de la fixture: su LoggerFactory le cambiaría el proveedor de scopes a la API principal
        .ConfigureTestServices(services =>
        {
            foreach (var capture in services.Where(d => ReferenceEquals(d.ImplementationInstance, fixture.Logs)).ToList())
                services.Remove(capture);
        }));

    public override async ValueTask DisposeAsync() => await limited.DisposeAsync();

    private Task<HttpResponseMessage> Post<T>(string path, T body, string? origin = null)
    {
        HttpRequestMessage request = new(HttpMethod.Post, path) { Content = JsonContent.Create(body, options: Json) };
        if (origin is not null)
            request.Headers.Add("Origin", origin);
        return limited.CreateClient().SendAsync(request, Ct);
    }

    private Task<HttpResponseMessage> Login() =>
        Post("/api/Auth/login", new LoginRequest("nadie@parquesur.test", Password));

    private Task<HttpResponseMessage> Forgot(string? origin = null) =>
        Post("/api/Auth/forgot-password", new ForgotPasswordRequest("nadie@parquesur.test"), origin);

    [Fact]
    public async Task Login_OverTheLimit_ReturnsTooManyRequestsWithRetryAfter()
    {
        for (var i = 0; i < Limit; i++)
            await Problem(await Login(), HttpStatusCode.Unauthorized);

        var response = await Login();

        await Problem(response, HttpStatusCode.TooManyRequests, RateLimitPolicies.RejectedCode);
        var retryAfter = int.Parse(Assert.Single(response.Headers.GetValues("Retry-After")));
        Assert.InRange(retryAfter, 1, 3600);
    }

    [Fact]
    public async Task ForgotPassword_OverTheLimit_ReturnsTooManyRequestsReadableByTheFrontend()
    {
        for (var i = 0; i < Limit; i++)
            await AssertStatus(await Forgot(), HttpStatusCode.NoContent);

        var response = await Forgot(ApiFixture.AllowedOrigin);

        await Problem(response, HttpStatusCode.TooManyRequests, RateLimitPolicies.RejectedCode);
        // Con los headers de CORS: el navegador deja que el frontend lea el 429
        Assert.Equal([ApiFixture.AllowedOrigin], response.Headers.GetValues("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Register_OverTheLimit_ReturnsTooManyRequests()
    {
        for (var i = 0; i < Limit; i++)
            await AssertStatus(await Post("/api/Auth/register", NewUser($"socio{i}@parquesur.test")), HttpStatusCode.Created);

        await Problem(await Post("/api/Auth/register", NewUser("otro@parquesur.test")), HttpStatusCode.TooManyRequests,
            RateLimitPolicies.RejectedCode);
    }

    [Fact]
    public async Task EachEndpointHasItsOwnLimit()
    {
        for (var i = 0; i <= Limit; i++)
            await Forgot();

        await Problem(await Login(), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task OtherEndpoints_AreNotLimited()
    {
        var client = limited.CreateClient();

        for (var i = 0; i <= Limit * 3; i++)
            await AssertStatus(await client.GetAsync("/health", Ct), HttpStatusCode.OK);
    }
}
