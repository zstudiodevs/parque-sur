using System.Net;
using System.Text.Json;
using NSubstitute;
using ParqueSur.Notifications.Application.Email;
using ParqueSur.Notifications.Contracts.Email;

namespace ParqueSur.Notifications.Application.Tests;

public class BrevoEmailTransportTests
{
    private const string ApiKey = "xkeysib-clave-de-prueba";
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly FakeHandler handler = new();

    private BrevoEmailTransport Transport(string from = "Club Parque Sur <avisos@parquesur.test>")
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(BrevoEmailTransport.HttpClientName)
            .Returns(_ => new HttpClient(handler) { BaseAddress = BrevoEmailTransport.BaseAddress });
        return new BrevoEmailTransport(factory, new EmailOptions(from, null, 587, null, null, true, null, EmailOptions.BrevoProvider, ApiKey));
    }

    [Fact]
    public async Task Deliver_PostsTheEmailToBrevo()
    {
        await Transport().DeliverAsync(new EmailMessage("juana@parquesur.test", "Afiliación aprobada", "Texto", "<p>Texto</p>"), Ct);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("https://api.brevo.com/v3/smtp/email"), request.Uri);
        Assert.Equal(ApiKey, request.ApiKey);
        using var json = JsonDocument.Parse(request.Body);
        var root = json.RootElement;
        Assert.Equal("avisos@parquesur.test", root.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("Club Parque Sur", root.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal("juana@parquesur.test", Assert.Single(root.GetProperty("to").EnumerateArray()).GetProperty("email").GetString());
        Assert.Equal("Afiliación aprobada", root.GetProperty("subject").GetString());
        Assert.Equal("Texto", root.GetProperty("textContent").GetString());
        Assert.Equal("<p>Texto</p>", root.GetProperty("htmlContent").GetString());
    }

    [Fact]
    public async Task Deliver_WithoutHtmlOrSenderName_OmitsThem()
    {
        await Transport("avisos@parquesur.test").DeliverAsync(new EmailMessage("juana@parquesur.test", "Asunto", "Texto"), Ct);

        using var json = JsonDocument.Parse(Assert.Single(handler.Requests).Body);
        Assert.False(json.RootElement.TryGetProperty("htmlContent", out _));
        Assert.False(json.RootElement.GetProperty("sender").TryGetProperty("name", out _));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Deliver_NotSuccessful_ThrowsWithTheStatusButNotTheKey(HttpStatusCode status)
    {
        handler.Status = status;
        handler.ResponseBody = """{"code":"unauthorized","message":"Key not found"}""";

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => Transport().DeliverAsync(new EmailMessage("juana@parquesur.test", "Asunto", "Texto"), Ct));

        Assert.Equal(status, ex.StatusCode);
        Assert.Contains(((int)status).ToString(), ex.Message);
        Assert.Contains("Key not found", ex.Message);
        Assert.DoesNotContain(ApiKey, ex.Message);
    }

    [Fact]
    public async Task Deliver_LongErrorBody_IsTruncated()
    {
        handler.Status = HttpStatusCode.BadRequest;
        handler.ResponseBody = new string('x', 5000);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => Transport().DeliverAsync(new EmailMessage("juana@parquesur.test", "Asunto", "Texto"), Ct));

        Assert.True(ex.Message.Length < 1000);
    }

    private sealed record CapturedRequest(HttpMethod Method, Uri? Uri, string? ApiKey, string Body);

    private sealed class FakeHandler : HttpMessageHandler
    {
        public List<CapturedRequest> Requests { get; } = [];
        public HttpStatusCode Status { get; set; } = HttpStatusCode.Created;
        public string ResponseBody { get; set; } = """{"messageId":"<1@smtp-relay.mailin.fr>"}""";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var apiKey = request.Headers.TryGetValues("api-key", out var values) ? values.Single() : null;
            Requests.Add(new CapturedRequest(request.Method, request.RequestUri, apiKey, await request.Content!.ReadAsStringAsync(cancellationToken)));
            return new HttpResponseMessage(Status) { Content = new StringContent(ResponseBody) };
        }
    }
}
