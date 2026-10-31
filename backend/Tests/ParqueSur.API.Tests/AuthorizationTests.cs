using System.Net;

namespace ParqueSur.API.Tests;

/// <summary>Quién puede llamar a cada endpoint: sin sesión → 401; endpoints de administración sin rol Admin → 403.</summary>
public class AuthorizationTests(ApiFixture fixture) : ApiTest(fixture)
{
    private static readonly string Id = Guid.NewGuid().ToString();

    public static TheoryData<string, string> AuthenticatedEndpoints => new()
    {
        { "POST", "/api/Auth/logout" },
        { "POST", "/api/Auth/change-password" },
        { "GET", "/api/Auth/me" },
        { "PUT", "/api/Users/me" },
        { "PUT", "/api/Users/me/whatsapp-consent" },
        { "GET", "/api/Sports" },
        { "GET", $"/api/Sports/{Id}" },
        { "GET", "/api/Plans" },
        { "GET", "/api/Memberships/me" },
        { "POST", "/api/Memberships/me" },
        { "POST", "/api/Memberships/me/withdraw" },
        { "POST", "/api/Memberships/me/members/account" },
        { "DELETE", $"/api/Memberships/me/members/{Id}" },
        { "POST", $"/api/Memberships/me/members/{Id}/enrollments" },
        { "DELETE", $"/api/Memberships/me/enrollments/{Id}" },
        { "GET", "/api/Coaches/me" },
        { "GET", $"/api/Coaches/me/categories/{Id}/players" },
        { "GET", "/api/Notifications" },
        { "GET", "/api/Notifications/unread-count" },
        { "GET", "/api/Notifications/channels" },
        { "POST", $"/api/Notifications/{Id}/read" },
        { "POST", "/api/Notifications/read-all" },
        { "GET", "/api/Matches/me" },
        { "GET", $"/api/Matches?categoryId={Id}" },
        { "GET", $"/api/Matches/{Id}" },
        { "POST", "/api/Matches" },
        { "PUT", $"/api/Matches/{Id}" },
        { "PUT", $"/api/Matches/{Id}/callups" },
        { "POST", $"/api/Matches/{Id}/cancel" },
        { "POST", $"/api/Matches/{Id}/callups/{Id}/response" },
        { "GET", "/api/Trainings/me" },
        { "GET", $"/api/Trainings?categoryId={Id}" },
        { "POST", "/api/Trainings" },
        { "PUT", $"/api/Trainings/{Id}" },
        { "DELETE", $"/api/Trainings/{Id}" },
        { "POST", $"/api/Trainings/{Id}/cancellations" },
        { "DELETE", $"/api/Trainings/{Id}/cancellations/2026-10-06" },
        { "GET", "/api/Billing/me" },
        // El hub de tiempo real también exige sesión
        { "POST", "/api/hubs/notifications/negotiate?negotiateVersion=1" },
    };

    public static TheoryData<string, string> AdminEndpoints => new()
    {
        { "GET", "/api/Sports?includeInactive=true" },
        { "POST", "/api/Sports" },
        { "PUT", $"/api/Sports/{Id}" },
        { "POST", $"/api/Sports/{Id}/deactivate" },
        { "POST", $"/api/Sports/{Id}/categories" },
        { "GET", $"/api/Sports/{Id}/fees" },
        { "DELETE", $"/api/Sports/{Id}/fees/{Id}" },
        { "GET", "/api/Plans?includeAll=true" },
        { "GET", $"/api/Plans/{Id}" },
        { "POST", "/api/Plans" },
        { "POST", $"/api/Plans/{Id}/fees" },
        { "GET", "/api/Memberships" },
        { "GET", "/api/Memberships/stats" },
        { "GET", "/api/Memberships/stats/revenue" },
        { "GET", "/api/Memberships/stats/composition" },
        { "GET", "/api/Memberships/stats/alerts" },
        { "GET", "/api/Memberships/stats/trends" },
        { "GET", $"/api/Memberships/{Id}" },
        { "POST", "/api/Memberships" },
        { "POST", $"/api/Memberships/{Id}/approve" },
        { "POST", $"/api/Memberships/{Id}/cancel" },
        { "POST", $"/api/Memberships/{Id}/members/minor" },
        { "POST", $"/api/Memberships/{Id}/members/{Id}/enrollments" },
        { "PUT", $"/api/Memberships/{Id}/enrollments/{Id}/category" },
        { "GET", "/api/Enrollments" },
        { "GET", $"/api/Enrollments/counts?sportId={Id}" },
        { "GET", "/api/Enrollments/stats" },
        { "GET", "/api/Coaches" },
        { "POST", "/api/Coaches" },
        { "POST", $"/api/Coaches/{Id}/end" },
        { "GET", "/api/Billing/stats" },
        { "GET", "/api/Billing/debtors" },
        { "GET", $"/api/Billing/memberships/{Id}" },
        { "POST", $"/api/Billing/memberships/{Id}/charges" },
        { "POST", $"/api/Billing/memberships/{Id}/payments" },
        { "POST", $"/api/Billing/charges/{Id}/void" },
        { "POST", $"/api/Billing/payments/{Id}/void" },
    };

    private static HttpRequestMessage Request(string method, string url) => new(new HttpMethod(method), url);

    [Theory]
    [MemberData(nameof(AuthenticatedEndpoints))]
    [MemberData(nameof(AdminEndpoints))]
    public async Task WithoutToken_ReturnsUnauthorized(string method, string url)
    {
        var response = await Anonymous().SendAsync(Request(method, url), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    public async Task AdminEndpoint_WithoutAdminRole_ReturnsForbidden(string method, string url)
    {
        var user = await SignIn("juana@parquesur.test");

        var response = await user.Client.SendAsync(Request(method, url), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/Sports?includeInactive=true")]
    [InlineData("/api/Plans?includeAll=true")]
    [InlineData("/api/Memberships")]
    [InlineData("/api/Memberships/stats")]
    [InlineData("/api/Memberships/stats/revenue")]
    [InlineData("/api/Memberships/stats/composition")]
    [InlineData("/api/Memberships/stats/alerts")]
    [InlineData("/api/Memberships/stats/trends")]
    [InlineData("/api/Enrollments")]
    [InlineData("/api/Enrollments/stats")]
    [InlineData("/api/Coaches")]
    [InlineData("/api/Billing/stats")]
    [InlineData("/api/Billing/debtors")]
    public async Task AdminEndpoint_WithAdminRole_ReturnsOk(string url)
    {
        var admin = await SignInAdmin();

        var response = await admin.Client.GetAsync(url, Ct);

        await AssertStatus(response, HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("/api/Sports")]
    [InlineData("/api/Plans")]
    [InlineData("/api/Coaches/me")]
    [InlineData("/api/Notifications")]
    [InlineData("/api/Notifications/unread-count")]
    [InlineData("/api/Notifications/channels")]
    [InlineData("/api/Matches/me")]
    [InlineData("/api/Trainings/me")]
    public async Task MemberEndpoint_WithSession_ReturnsOk(string url)
    {
        var user = await SignIn("juana@parquesur.test");

        await AssertStatus(await user.Client.GetAsync(url, Ct), HttpStatusCode.OK);
    }
}
