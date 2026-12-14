using System.Net;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Tests;

/// <summary>
/// Quién puede llamar a cada endpoint: sin sesión → 401; los de la oficina (política Staff) sin rol Admin ni Secretary → 403;
/// los solo de Admin (personal) también con Secretary → 403.
/// </summary>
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
        { "GET", $"/api/Coaches/me/categories/{Id}/players/export" },
        { "GET", "/api/Committees/me" },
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
        { "GET", "/api/SportEvents/me" },
        { "GET", $"/api/SportEvents?sportId={Id}" },
        { "GET", $"/api/SportEvents/{Id}" },
        { "POST", "/api/SportEvents" },
        { "PUT", $"/api/SportEvents/{Id}" },
        { "POST", $"/api/SportEvents/{Id}/cancel" },
        { "POST", $"/api/SportEvents/{Id}/responses/{Id}" },
        { "GET", "/api/Billing/me" },
        // El hub de tiempo real también exige sesión
        { "POST", "/api/hubs/notifications/negotiate?negotiateVersion=1" },
    };

    public static TheoryData<string, string> StaffEndpoints => new()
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
        { "GET", "/api/Memberships/export" },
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
        { "POST", $"/api/Memberships/{Id}/enrollments/{Id}/bonify" },
        { "POST", $"/api/Memberships/{Id}/enrollments/{Id}/unbonify" },
        { "PUT", $"/api/Memberships/{Id}/plan" },
        { "GET", "/api/Enrollments" },
        { "GET", "/api/Enrollments/export" },
        { "GET", $"/api/Enrollments/counts?sportId={Id}" },
        { "GET", "/api/Enrollments/stats" },
        { "GET", "/api/Coaches" },
        { "POST", "/api/Coaches" },
        { "POST", $"/api/Coaches/{Id}/end" },
        { "GET", "/api/Committees" },
        { "POST", "/api/Committees" },
        { "POST", $"/api/Committees/{Id}/end" },
        { "GET", "/api/Billing/stats" },
        { "GET", "/api/Billing/debtors" },
        { "GET", "/api/Billing/debtors/export" },
        { "GET", $"/api/Billing/memberships/{Id}" },
        { "POST", $"/api/Billing/memberships/{Id}/charges" },
        { "POST", $"/api/Billing/memberships/{Id}/payments" },
        { "POST", $"/api/Billing/charges/{Id}/void" },
        { "POST", $"/api/Billing/payments/{Id}/void" },
    };

    /// <summary>Solo Admin: la Secretaría tampoco puede.</summary>
    public static TheoryData<string, string> AdminOnlyEndpoints => new()
    {
        { "GET", "/api/Staff" },
        { "POST", "/api/Staff" },
        { "DELETE", $"/api/Staff/{Id}/roles/Secretary" },
    };

    /// <summary>Lecturas de la oficina que responden 200 sin datos.</summary>
    public static TheoryData<string, string> StaffReads => new()
    {
        { Roles.Admin, "/api/Sports?includeInactive=true" },
        { Roles.Admin, "/api/Plans?includeAll=true" },
        { Roles.Admin, "/api/Memberships" },
        { Roles.Admin, "/api/Memberships/stats" },
        { Roles.Admin, "/api/Memberships/stats/revenue" },
        { Roles.Admin, "/api/Memberships/stats/composition" },
        { Roles.Admin, "/api/Memberships/stats/alerts" },
        { Roles.Admin, "/api/Memberships/stats/trends" },
        { Roles.Admin, "/api/Enrollments" },
        { Roles.Admin, "/api/Enrollments/stats" },
        { Roles.Admin, "/api/Coaches" },
        { Roles.Admin, "/api/Committees" },
        { Roles.Admin, "/api/Billing/stats" },
        { Roles.Admin, "/api/Billing/debtors" },
        { Roles.Admin, "/api/Memberships/export" },
        { Roles.Admin, "/api/Enrollments/export" },
        { Roles.Admin, "/api/Billing/debtors/export" },
        { Roles.Admin, "/api/Staff" },
        { Roles.Secretary, "/api/Sports?includeInactive=true" },
        { Roles.Secretary, "/api/Plans?includeAll=true" },
        { Roles.Secretary, "/api/Memberships" },
        { Roles.Secretary, "/api/Memberships/stats" },
        { Roles.Secretary, "/api/Memberships/stats/revenue" },
        { Roles.Secretary, "/api/Memberships/stats/composition" },
        { Roles.Secretary, "/api/Memberships/stats/alerts" },
        { Roles.Secretary, "/api/Memberships/stats/trends" },
        { Roles.Secretary, "/api/Enrollments" },
        { Roles.Secretary, "/api/Enrollments/stats" },
        { Roles.Secretary, "/api/Coaches" },
        { Roles.Secretary, "/api/Committees" },
        { Roles.Secretary, "/api/Billing/stats" },
        { Roles.Secretary, "/api/Billing/debtors" },
        { Roles.Secretary, "/api/Memberships/export" },
        { Roles.Secretary, "/api/Enrollments/export" },
        { Roles.Secretary, "/api/Billing/debtors/export" },
    };

    private static HttpRequestMessage Request(string method, string url) => new(new HttpMethod(method), url);

    [Theory]
    [MemberData(nameof(AuthenticatedEndpoints))]
    [MemberData(nameof(StaffEndpoints))]
    [MemberData(nameof(AdminOnlyEndpoints))]
    public async Task WithoutToken_ReturnsUnauthorized(string method, string url)
    {
        var response = await Anonymous().SendAsync(Request(method, url), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(StaffEndpoints))]
    [MemberData(nameof(AdminOnlyEndpoints))]
    public async Task StaffEndpoint_WithoutRole_ReturnsForbidden(string method, string url)
    {
        var user = await SignIn("juana@parquesur.test");

        var response = await user.Client.SendAsync(Request(method, url), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(AdminOnlyEndpoints))]
    public async Task AdminOnlyEndpoint_AsSecretary_ReturnsForbidden(string method, string url)
    {
        var secretary = await SignInSecretary();

        var response = await secretary.Client.SendAsync(Request(method, url), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(StaffEndpoints))]
    public async Task StaffEndpoint_AsSecretary_IsNotForbidden(string method, string url)
    {
        var secretary = await SignInSecretary();

        var response = await secretary.Client.SendAsync(Request(method, url), Ct);

        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(StaffReads))]
    public async Task StaffRead_WithRole_ReturnsOk(string role, string url)
    {
        var session = await SignIn("personal@parquesur.test", "Sofía", role: role);

        var response = await session.Client.GetAsync(url, Ct);

        await AssertStatus(response, HttpStatusCode.OK);
    }

    /// <summary>La Secretaría no gestiona partidos ni entrenamientos (solo Admin, entrenadores y, más adelante, subcomisiones).</summary>
    [Theory]
    [InlineData("/api/Matches?categoryId={0}")]
    [InlineData("/api/Trainings?categoryId={0}")]
    public async Task ScheduleManagement_AsSecretary_ReturnsForbidden(string url)
    {
        var admin = await SignInAdmin();
        var (_, category) = await CreateSport(admin.Client);
        var secretary = await SignInSecretary();

        var response = await secretary.Client.GetAsync(string.Format(url, category.Id), Ct);

        await Problem(response, HttpStatusCode.Forbidden, "NotMatchManager");
    }

    [Theory]
    [InlineData("/api/Sports")]
    [InlineData("/api/Plans")]
    [InlineData("/api/Coaches/me")]
    [InlineData("/api/Committees/me")]
    [InlineData("/api/Notifications")]
    [InlineData("/api/Notifications/unread-count")]
    [InlineData("/api/Notifications/channels")]
    [InlineData("/api/Matches/me")]
    [InlineData("/api/Trainings/me")]
    [InlineData("/api/SportEvents/me")]
    public async Task MemberEndpoint_WithSession_ReturnsOk(string url)
    {
        var user = await SignIn("juana@parquesur.test");

        await AssertStatus(await user.Client.GetAsync(url, Ct), HttpStatusCode.OK);
    }
}
