using System.Net;
using Microsoft.EntityFrameworkCore;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Tests;

/// <summary>Arranque de la API, configuración de la fixture, ruteo y CORS.</summary>
public class ApiInfrastructureTests(ApiFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Startup_UsesTestDatabaseWithAllModules() =>
        Assert.Equal(["Billing", "Members", "Notifications", "Schedule", "Sports", "Users"], (await Fixture.GetTableSchemas()).Order());

    [Fact]
    public async Task Api_WritesToTheTestDatabase()
    {
        var userId = await Register(NewUser("juana@parquesur.test"));

        var stored = await Fixture.RunContext(context => context.Database
            .SqlQuery<Guid>($"""SELECT "Id" AS "Value" FROM "Users"."AspNetUsers" """)
            .ToListAsync(Ct));

        Assert.Equal([userId], stored);
    }

    [Fact]
    public async Task Startup_SeedsRoles()
    {
        var roles = await Fixture.RunContext(context => context.Database
            .SqlQueryRaw<string>("""SELECT "Name" AS "Value" FROM "Users"."AspNetRoles" """)
            .ToListAsync(Ct));

        Assert.Equal(Roles.All.Order(), roles.Order());
    }

    [Fact]
    public async Task OpenApi_IsOnlyExposedInDevelopment()
    {
        var response = await Anonymous().GetAsync("/openapi/v1.json", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/NoExiste")]
    [InlineData("/api/Sports/no-es-un-guid")]
    [InlineData("/api/Memberships/123")]
    public async Task UnknownRoutesAndInvalidIds_ReturnNotFound(string url)
    {
        var admin = await SignInAdmin();

        var response = await admin.Client.GetAsync(url, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cors_AllowsConfiguredOrigin()
    {
        var response = await Anonymous().SendAsync(Preflight(ApiFixture.AllowedOrigin), Ct);

        Assert.Equal([ApiFixture.AllowedOrigin], response.Headers.GetValues("Access-Control-Allow-Origin"));
        Assert.Contains("authorization", response.Headers.GetValues("Access-Control-Allow-Headers").Single().ToLowerInvariant());
    }

    [Fact]
    public async Task Cors_RejectsOtherOrigins()
    {
        var response = await Anonymous().SendAsync(Preflight("http://evil.test"), Ct);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        HttpRequestMessage request = new(HttpMethod.Options, "/api/Auth/login");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return request;
    }
}
