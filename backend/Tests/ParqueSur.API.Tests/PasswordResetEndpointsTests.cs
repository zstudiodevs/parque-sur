using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using ParqueSur.API.Controllers;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.API.Tests;

/// <summary>"¿Olvidaste tu contraseña?": pedido por email, enlace con el token y contraseña nueva (y los emails de los avisos).</summary>
public partial class PasswordResetEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    private const string NewPassword = "Nueva456?";

    [GeneratedRegex(@"/reset-password\?token=([A-Za-z0-9_-]+)")]
    private static partial Regex TokenInLink();

    private Task<HttpResponseMessage> Forgot(string email) =>
        Anonymous().PostAsJsonAsync("/api/Auth/forgot-password", new ForgotPasswordRequest(email), Json, Ct);

    private Task<HttpResponseMessage> Reset(string token, string password = NewPassword) =>
        Anonymous().PostAsJsonAsync("/api/Auth/reset-password", new ResetPasswordRequest(token, password), Json, Ct);

    /// <summary>Pide el enlace y devuelve el token del email que llegó.</summary>
    private async Task<string> RequestToken(string email)
    {
        await AssertStatus(await Forgot(email), HttpStatusCode.NoContent);
        var message = await Fixture.Emails.WaitFor(m => m.To == email && m.Subject == "Elige una contraseña nueva");
        return TokenInLink().Match(message.TextBody).Groups[1].Value;
    }

    [Fact]
    public async Task Forgot_SendsEmailWithLinkToTheFrontend()
    {
        await SignIn("juana@parquesur.test");

        await AssertStatus(await Forgot("juana@parquesur.test"), HttpStatusCode.NoContent);

        var message = await Fixture.Emails.WaitFor(m => m.To == "juana@parquesur.test");
        Assert.Equal("Elige una contraseña nueva", message.Subject);
        Assert.Contains($"{AppUrls.DefaultFrontendUrl}/reset-password?token=", message.TextBody);
        Assert.Contains("Hola, Juana:", message.TextBody);
    }

    [Fact]
    public async Task Forgot_UnknownEmail_SameAnswerAndNoEmail()
    {
        await AssertStatus(await Forgot("nadie@parquesur.test"), HttpStatusCode.NoContent);

        await Fixture.Emails.AssertNone(_ => true);
    }

    [Fact]
    public async Task Forgot_AgainRightAway_SendsOnlyOneEmail()
    {
        await SignIn("juana@parquesur.test");

        await AssertStatus(await Forgot("juana@parquesur.test"), HttpStatusCode.NoContent);
        await AssertStatus(await Forgot("juana@parquesur.test"), HttpStatusCode.NoContent);

        await Fixture.Emails.WaitFor(_ => true);
        await Task.Delay(300, Ct);
        Assert.Single(Fixture.Emails.Sent);
    }

    [Fact]
    public async Task Reset_ChangesPasswordAndClosesAllSessions()
    {
        var juana = await SignIn("juana@parquesur.test");
        var token = await RequestToken("juana@parquesur.test");

        await AssertStatus(await Reset(token), HttpStatusCode.NoContent);

        await Login("juana@parquesur.test", NewPassword);
        var oldPassword = await Anonymous().PostAsJsonAsync("/api/Auth/login", new LoginRequest("juana@parquesur.test", Password), Json, Ct);
        await AssertStatus(oldPassword, HttpStatusCode.Unauthorized);
        HttpRequestMessage refresh = new(HttpMethod.Post, "/api/Auth/refresh");
        refresh.Headers.Add(AuthController.RefreshTokenHeader, juana.Tokens.RefreshToken);
        await AssertStatus(await Anonymous().SendAsync(refresh, Ct), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reset_SameLinkTwice_ReturnsBadRequest()
    {
        await SignIn("juana@parquesur.test");
        var token = await RequestToken("juana@parquesur.test");
        await AssertStatus(await Reset(token), HttpStatusCode.NoContent);

        var problem = await Problem(await Reset(token, "Otra789$"), HttpStatusCode.BadRequest);

        Assert.Equal("Invalid or expired password reset token.", problem.Detail);
    }

    [Fact]
    public async Task Reset_Expired_ReturnsBadRequest()
    {
        await SignIn("juana@parquesur.test");
        var token = await RequestToken("juana@parquesur.test");

        Fixture.Clock.SetUtcNow(Fixture.Clock.UtcNow.AddHours(1));

        var problem = await Problem(await Reset(token), HttpStatusCode.BadRequest);
        Assert.Equal("Invalid or expired password reset token.", problem.Detail);
    }

    [Fact]
    public async Task Reset_WeakPassword_ReturnsBadRequestAndTheLinkStillWorks()
    {
        await SignIn("juana@parquesur.test");
        var token = await RequestToken("juana@parquesur.test");

        var problem = await Problem(await Reset(token, "corta"), HttpStatusCode.BadRequest);

        Assert.StartsWith("Password change failed:", problem.Detail);
        await AssertStatus(await Reset(token), HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("inventado")]
    public async Task Reset_UnknownToken_ReturnsBadRequest(string token) =>
        await Problem(await Reset(token), HttpStatusCode.BadRequest);

    // --- Avisos por email --------------------------------------------------------------------------

    [Fact]
    public async Task ApprovingMembership_EmailsTheHolder()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client, "Individual", PlanKind.Individual);
        var juana = await SignIn("juana@parquesur.test");

        var membership = await ActiveMembership(admin.Client, juana, plan.Id);

        var message = await Fixture.Emails.WaitFor(m => m.To == "juana@parquesur.test");
        Assert.Equal("Tu afiliación fue aprobada", message.Subject);
        Assert.Contains($"{AppUrls.DefaultFrontendUrl}/membership", message.TextBody);
        Assert.NotEqual(Guid.Empty, membership.Id);
    }

    [Fact]
    public async Task NotificationsWithoutEmail_OnlyStayInTheApp()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client, "Individual", PlanKind.Individual);
        var (_, category) = await CreateSport(admin.Client);
        var juana = await SignIn("juana@parquesur.test");
        var membership = await ActiveMembership(admin.Client, juana, plan.Id);
        await Fixture.Emails.WaitFor(m => m.Subject == "Tu afiliación fue aprobada");
        Fixture.Emails.Clear();

        var enrolled = await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/{membership.Members[0].Id}/enrollments", new { categoryId = category.Id }, Json, Ct);
        await AssertStatus(enrolled, HttpStatusCode.OK);

        await Fixture.Emails.AssertNone(_ => true);
    }

    /// <summary>El ataque: registrar la cuenta con el email de otro y un "nombre" con HTML o un enlace, y que el club se lo mande.</summary>
    [Theory]
    [InlineData("<a href=https://sitio.test>Entra</a>", "Pérez")]
    [InlineData("Juana", "https://sitio.test")]
    public async Task Register_WithMarkupOrLinksInTheName_IsRejectedAndNothingIsSent(string firstName, string lastName)
    {
        var response = await Anonymous().PostAsJsonAsync(
            "/api/Auth/register", NewUser("victima@parquesur.test", firstName, lastName), Json, Ct);
        await AssertStatus(response, HttpStatusCode.BadRequest);

        await AssertStatus(await Forgot("victima@parquesur.test"), HttpStatusCode.NoContent);

        await Fixture.Emails.AssertNone(_ => true);
    }

    [Fact]
    public async Task Register_WithAHugeName_IsRejected() =>
        await AssertStatus(
            await Anonymous().PostAsJsonAsync("/api/Auth/register", NewUser("juana@parquesur.test", new string('a', 200_000)), Json, Ct),
            HttpStatusCode.BadRequest);
}
