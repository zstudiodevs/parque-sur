using System.Net;
using System.Net.Http.Json;
using ParqueSur.API.Observability;
using ParqueSur.Sports.Contracts.Dtos;

namespace ParqueSur.API.Tests;

/// <summary>CorrelationId por request, usuario e IP en los logs, y el health check.</summary>
public class ObservabilityTests(ApiFixture fixture) : ApiTest(fixture)
{
    private const string Header = RequestContextMiddleware.CorrelationIdHeader;

    private static HttpRequestMessage Get(string url, string? correlationId = null)
    {
        HttpRequestMessage request = new(HttpMethod.Get, url);
        if (correlationId is not null)
            request.Headers.Add(Header, correlationId);
        return request;
    }

    private static string CorrelationOf(HttpResponseMessage response) => Assert.Single(response.Headers.GetValues(Header));

    [Fact]
    public async Task EveryResponse_CarriesAGeneratedCorrelationId()
    {
        var response = await Anonymous().SendAsync(Get("/api/Sports"), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        // Sin header propio, es el TraceId de la traza (32 hex): logs y trazas se buscan con el mismo id
        Assert.Matches("^[0-9a-f]{32}$", CorrelationOf(response));
    }

    [Fact]
    public async Task ReceivedCorrelationId_IsKept()
    {
        var response = await Anonymous().SendAsync(Get("/api/Sports", "frontend-1234.abc"), Ct);

        Assert.Equal("frontend-1234.abc", CorrelationOf(response));
    }

    [Theory]
    [InlineData("con espacios")]
    [InlineData("<script>")]
    public async Task InvalidCorrelationId_IsReplaced(string received)
    {
        var response = await Anonymous().SendAsync(Get("/api/Sports", received), Ct);

        Assert.Matches("^[0-9a-f]{32}$", CorrelationOf(response));
    }

    [Fact]
    public async Task TooLongCorrelationId_IsReplaced()
    {
        var response = await Anonymous().SendAsync(Get("/api/Sports", new string('a', 65)), Ct);

        Assert.NotEqual(new string('a', 65), CorrelationOf(response));
    }

    [Fact]
    public async Task RequestLogs_StartAndFinishWithStatusAndUser()
    {
        var admin = await SignInAdmin();
        var correlationId = Guid.NewGuid().ToString("N");

        await admin.Client.SendAsync(Get("/api/Sports", correlationId), Ct);

        var logs = Fixture.Logs.ForCorrelation(correlationId);
        var started = Assert.Single(logs, l => l.EventId == 7001);
        var finished = Assert.Single(logs, l => l.EventId == 7002);
        Assert.Equal(("GET", "/api/Sports"), (started.Properties["Method"], started.Properties["Path"]));
        Assert.Equal((200, admin.UserId.ToString()), (finished.Properties["StatusCode"], finished.Properties["UserId"]));
    }

    [Fact]
    public async Task ModuleLogs_CarryCorrelationUserAndClientIp()
    {
        var admin = await SignInAdmin();
        var correlationId = Guid.NewGuid().ToString("N");
        HttpRequestMessage request = new(HttpMethod.Post, "/api/Sports") { Content = JsonContent.Create(new CreateSportRequest("Hockey")) };
        request.Headers.Add(Header, correlationId);

        await AssertStatus(await admin.Client.SendAsync(request, Ct), HttpStatusCode.Created);

        // El log de Sports.Persistence (3xxx) sabe quién hizo el alta y desde qué request
        var created = Assert.Single(Fixture.Logs.ForCorrelation(correlationId), l => l.EventId is >= 3000 and < 4000);
        Assert.Equal(admin.UserId.ToString(), created.Scope[UserContextMiddleware.UserIdKey]);
        Assert.True(created.Scope.ContainsKey(RequestContextMiddleware.ClientIpKey));
    }

    [Fact]
    public async Task AnonymousRequest_FinishesWithoutUser()
    {
        var correlationId = Guid.NewGuid().ToString("N");

        await Anonymous().SendAsync(Get("/api/Sports", correlationId), Ct);

        var finished = Assert.Single(Fixture.Logs.ForCorrelation(correlationId), l => l.EventId == 7002);
        Assert.Equal(401, finished.Properties["StatusCode"]);
        Assert.Null(finished.Properties["UserId"]);
        Assert.DoesNotContain(UserContextMiddleware.UserIdKey, finished.Scope.Keys);
    }

    [Fact]
    public async Task HealthCheck_IsAnonymousAndNotLogged()
    {
        var before = Fixture.Logs.Entries.Count(l => l.EventId == 7001);

        var response = await Anonymous().GetAsync(ObservabilityExtensions.HealthPath, Ct);

        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(Ct));
        Assert.False(response.Headers.Contains(Header));
        Assert.Equal(before, Fixture.Logs.Entries.Count(l => l.EventId == 7001));
    }
}
