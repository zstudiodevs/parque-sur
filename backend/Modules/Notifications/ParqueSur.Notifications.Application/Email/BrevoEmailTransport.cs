using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json.Serialization;
using ParqueSur.Notifications.Contracts.Email;

namespace ParqueSur.Notifications.Application.Email;

/// <summary>
/// Envío por la API HTTP de Brevo (<c>POST /v3/smtp/email</c>, header <c>api-key</c>). Es el transporte de producción:
/// Render bloquea el SMTP saliente. Una respuesta que no sea 2xx lanza <see cref="HttpRequestException"/> y el
/// <see cref="EmailDispatcher"/> reintenta.
/// </summary>
internal sealed class BrevoEmailTransport(IHttpClientFactory httpClientFactory, EmailOptions options) : IEmailTransport
{
    public const string HttpClientName = "Brevo";
    public static readonly Uri BaseAddress = new("https://api.brevo.com/");
    public const string SendPath = "v3/smtp/email";

    /// <summary>Hasta dónde se copia el cuerpo de un error en la excepción (Brevo responde <c>{ code, message }</c>).</summary>
    private const int MaxErrorBodyLength = 500;

    private readonly BrevoAddress sender = Sender(options.From);

    public async Task DeliverAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, SendPath)
        {
            Content = JsonContent.Create(new BrevoEmail(sender, [new BrevoAddress(message.To)], message.Subject, message.TextBody, message.HtmlBody)),
        };
        request.Headers.Add("api-key", options.ApiKey);
        request.Headers.Accept.ParseAdd("application/json");

        using var response = await client.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (body.Length > MaxErrorBodyLength)
            body = body[..MaxErrorBodyLength];
        throw new HttpRequestException(
            $"Brevo rejected the email ({(int)response.StatusCode} {response.ReasonPhrase}): {body}", inner: null, response.StatusCode);
    }

    /// <summary>"Club Parque Sur &lt;avisos@club.test&gt;" → nombre y dirección (el nombre puede faltar).</summary>
    internal static BrevoAddress Sender(string from)
    {
        var address = new MailAddress(from);
        return new BrevoAddress(address.Address, string.IsNullOrWhiteSpace(address.DisplayName) ? null : address.DisplayName);
    }

    internal sealed record BrevoAddress(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("name"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Name = null);

    private sealed record BrevoEmail(
        [property: JsonPropertyName("sender")] BrevoAddress Sender,
        [property: JsonPropertyName("to")] IReadOnlyList<BrevoAddress> To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("textContent")] string TextContent,
        [property: JsonPropertyName("htmlContent"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? HtmlContent);
}
