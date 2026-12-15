using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;
using ParqueSur.Sports.Contracts.Dtos;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.API.Tests;

/// <summary>
/// Base de los tests de la API: vacía la base al empezar y ofrece clientes HTTP anónimos o con sesión, obtenida por el
/// flujo real (registro + login). Los Admin se crean como en producción: rol asignado por SQL y login posterior.
/// </summary>
public abstract class ApiTest(ApiFixture fixture) : IAsyncLifetime
{
    /// <summary>Como el <c>JsonStringEnumConverter</c> de Program.cs: los enums viajan como string.</summary>
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    protected const string Password = "Secreta123!";

    protected ApiFixture Fixture { get; } = fixture;

    /// <summary>Hoy en el club para la API (su reloj arranca cada test en <see cref="TestClock.Start"/>).</summary>
    protected static DateOnly Today { get; } = new TestClock().Today;

    /// <summary>Cancelación del test (xUnit la dispara si se corta la ejecución).</summary>
    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    public virtual async ValueTask InitializeAsync()
    {
        await Fixture.ResetAsync();
        Fixture.Emails.Clear();
        Fixture.WhatsApp.Clear();
    }

    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;

    // --- Clientes y sesión -----------------------------------------------------------------------

    protected HttpClient Anonymous() => Fixture.Factory.CreateClient();

    protected HttpClient WithToken(string accessToken)
    {
        var client = Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    protected static CreateUserRequest NewUser(
        string email, string firstName = "Juana", string lastName = "Pérez", DateOnly? birthDate = null, Gender gender = Gender.Female) =>
        new(firstName, lastName, "Av. Siempre Viva", "742", null, "Rosario", birthDate ?? new DateOnly(1990, 5, 20), gender, email, "+5491123456789", Password, AcceptPrivacyPolicy: true);

    protected async Task<Guid> Register(CreateUserRequest request)
    {
        var response = await Anonymous().PostAsJsonAsync("/api/Auth/register", request, Json, Ct);
        return await Read<Guid>(response, HttpStatusCode.Created);
    }

    protected async Task<AuthTokensResponse> Login(string email, string password = Password)
    {
        var response = await Anonymous().PostAsJsonAsync("/api/Auth/login", new LoginRequest(email, password), Json, Ct);
        return await Read<AuthTokensResponse>(response);
    }

    /// <summary>Usuario registrado y con sesión (Admin si <paramref name="admin"/>; con <paramref name="role"/>, ese rol).</summary>
    protected async Task<Session> SignIn(
        string email, string firstName = "Juana", DateOnly? birthDate = null, Gender gender = Gender.Female, bool admin = false,
        string? role = null)
    {
        var userId = await Register(NewUser(email, firstName, birthDate: birthDate, gender: gender));
        if (admin)
            await GrantAdmin(userId);
        if (role is not null)
            await GrantRole(userId, role);
        var tokens = await Login(email);
        return new Session(userId, email, tokens, WithToken(tokens.AccessToken));
    }

    protected Task<Session> SignInAdmin() => SignIn("admin@parquesur.test", "Admin", admin: true);

    protected Task<Session> SignInSecretary() => SignIn("secretaria@parquesur.test", "Sofía", role: Roles.Secretary);

    /// <summary>Asigna el rol Admin como <c>sql/assign-roles.sql</c> (el rol aparece en el JWT del siguiente login).</summary>
    protected Task GrantAdmin(Guid userId) => GrantRole(userId, Roles.Admin);

    protected Task GrantRole(Guid userId, string role) =>
        Fixture.RunContext(context => context.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO "Users"."AspNetUserRoles" ("UserId", "RoleId") SELECT {userId}, "Id" FROM "Users"."AspNetRoles" WHERE "Name" = {role}"""));

    protected sealed record Session(Guid UserId, string Email, AuthTokensResponse Tokens, HttpClient Client);

    // --- Respuestas ------------------------------------------------------------------------------

    protected static async Task<T> Read<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        await AssertStatus(response, expected);
        return (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }

    protected static async Task AssertStatus(HttpResponseMessage response, HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
            Assert.Fail($"Expected {(int)expected} {expected} but got {(int)response.StatusCode} {response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(Ct));
    }

    /// <summary>Un <see cref="ProblemDetails"/> con el status esperado (y su <c>code</c>, en Sports y Members).</summary>
    protected static async Task<ProblemDetails> Problem(HttpResponseMessage response, HttpStatusCode expected, string? code = null)
    {
        await AssertStatus(response, expected);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>(Json, Ct))!;
        Assert.Equal((int)expected, problem.Status);
        if (code is not null)
            Assert.Equal(code, CodeOf(problem));
        return problem;
    }

    protected static string? CodeOf(ProblemDetails problem) =>
        problem.Extensions.TryGetValue("code", out var code) ? code?.ToString() : null;

    // --- Datos del club (por la API, como Admin) -------------------------------------------------

    protected static async Task<PlanDto> CreatePlan(HttpClient admin, string name = "Grupo familiar", PlanKind kind = PlanKind.Family, decimal? fee = 10000)
    {
        var plan = await Read<PlanDto>(await admin.PostAsJsonAsync("/api/Plans", new CreatePlanRequest(name, kind, null, true), Json, Ct), HttpStatusCode.Created);
        if (fee is { } amount)
            await Read<PlanFeeDto>(await admin.PostAsJsonAsync($"/api/Plans/{plan.Id}/fees", new AddPlanFeeRequest(amount, Today), Json, Ct), HttpStatusCode.Created);
        return plan;
    }

    protected static async Task<(SportDto Sport, CategoryDto Category)> CreateSport(
        HttpClient admin, string name = "Hockey", decimal? fee = 1500, CategoryGender gender = CategoryGender.Female)
    {
        var sport = await Read<SportDto>(await admin.PostAsJsonAsync("/api/Sports", new CreateSportRequest(name), Json, Ct), HttpStatusCode.Created);
        var category = await Read<CategoryDto>(
            await admin.PostAsJsonAsync($"/api/Sports/{sport.Id}/categories", new SaveCategoryRequest("Primera", gender, null, null), Json, Ct),
            HttpStatusCode.Created);
        if (fee is { } amount)
            await Read<SportFeeDto>(await admin.PostAsJsonAsync($"/api/Sports/{sport.Id}/fees", new AddSportFeeRequest(amount, Today), Json, Ct), HttpStatusCode.Created);
        return (sport, category);
    }

    /// <summary>Afiliación pedida por el socio y aprobada por el Admin.</summary>
    protected static async Task<MembershipDto> ActiveMembership(HttpClient admin, Session member, Guid planId)
    {
        var requested = await Read<MembershipDto>(await member.Client.PostAsJsonAsync("/api/Memberships/me", new RequestMembershipRequest(planId), Json, Ct));
        return await Read<MembershipDto>(await admin.PostAsJsonAsync($"/api/Memberships/{requested.Id}/approve", new ApproveMembershipRequest(null), Json, Ct));
    }
}
