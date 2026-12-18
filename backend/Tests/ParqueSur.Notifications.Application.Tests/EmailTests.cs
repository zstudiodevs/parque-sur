using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Notifications.Application.Email;
using ParqueSur.Notifications.Contracts.Email;

namespace ParqueSur.Notifications.Application.Tests;

public class EmailTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static readonly EmailMessage Message = new("juana@parquesur.test", "Asunto", "Texto", "<p>Texto</p>");

    private readonly IEmailTransport transport = Substitute.For<IEmailTransport>();

    private EmailDispatcher Dispatcher(EmailQueue? queue = null) =>
        new(queue ?? new EmailQueue(), transport, NullLogger<EmailDispatcher>.Instance) { RetryDelay = TimeSpan.Zero };

    [Fact]
    public async Task Dispatcher_DeliversWhatIsQueued()
    {
        var queue = new EmailQueue();
        var delivered = new TaskCompletionSource<EmailMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        transport.DeliverAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .Returns(call => { delivered.TrySetResult(call.Arg<EmailMessage>()); return Task.CompletedTask; });
        using var dispatcher = Dispatcher(queue);
        await dispatcher.StartAsync(Ct);

        await queue.SendAsync(Message, Ct);

        Assert.Same(Message, await delivered.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        await dispatcher.StopAsync(Ct);
    }

    [Fact]
    public async Task Dispatcher_Stop_EndsWithoutThrowing()
    {
        using var dispatcher = Dispatcher();
        await dispatcher.StartAsync(Ct);

        await dispatcher.StopAsync(Ct);

        // BackgroundService arranca ExecuteAsync con Task.Run(…, token): si se detiene antes de que empiece (con la
        // máquina cargada), la tarea termina cancelada sin ejecutarse. Lo que importa es que termine y sin error.
        Assert.True(dispatcher.ExecuteTask!.IsCompleted);
        Assert.False(dispatcher.ExecuteTask.IsFaulted);
    }

    [Fact]
    public async Task Deliver_FailsOnce_Retries()
    {
        transport.DeliverAsync(Message, Arg.Any<CancellationToken>())
            .Returns(_ => throw new IOException("Servidor ocupado"), _ => Task.CompletedTask);

        await Dispatcher().DeliverAsync(Message, Ct);

        await transport.Received(2).DeliverAsync(Message, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deliver_AlwaysFails_GivesUpAfterMaxAttemptsWithoutThrowing()
    {
        transport.DeliverAsync(Message, Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Sin servidor"));

        await Dispatcher().DeliverAsync(Message, Ct);

        await transport.Received(EmailDispatcher.MaxAttempts).DeliverAsync(Message, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deliver_Cancelled_Propagates()
    {
        transport.DeliverAsync(Message, Arg.Any<CancellationToken>()).ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() => Dispatcher().DeliverAsync(Message, Ct));
    }

    [Fact]
    public void Template_EscapesHtmlAndKeepsTextPlain()
    {
        var message = EmailTemplates.Build("a@parquesur.test", "Asunto", ["Hola, <Juana>:", "Tom & Jerry"], ("Ver", "https://club.test/x?a=1&b=2"), "Pie");

        Assert.Equal("Hola, <Juana>:\n\nTom & Jerry\n\nVer: https://club.test/x?a=1&b=2\n\n—\nPie", message.TextBody);
        Assert.Contains("Hola, &lt;Juana&gt;:", message.HtmlBody);
        Assert.Contains("Tom &amp; Jerry", message.HtmlBody);
        Assert.Contains("href=\"https://club.test/x?a=1&amp;b=2\"", message.HtmlBody);
    }

    [Fact]
    public void Options_Defaults()
    {
        var options = EmailOptions.Read(new ConfigurationBuilder().Build());

        Assert.Equal(new EmailOptions(EmailOptions.DefaultFrom, null, 587, null, null, true, null), options);
    }

    [Fact]
    public void Options_ReadsTheEmailSection()
    {
        var options = EmailOptions.Read(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:From"] = "Club <club@parquesur.test>",
            ["Email:Smtp:Host"] = "mailpit",
            ["Email:Smtp:Port"] = "1025",
            ["Email:Smtp:User"] = "usuario",
            ["Email:Smtp:Password"] = "clave",
            ["Email:Smtp:EnableSsl"] = "false",
            ["Email:PickupDirectory"] = " ",
        }).Build());

        Assert.Equal(new EmailOptions("Club <club@parquesur.test>", "mailpit", 1025, "usuario", "clave", false, null), options);
    }

    [Fact]
    public void Options_ReadsTheProviderNormalized()
    {
        var options = EmailOptions.Read(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:Provider"] = " BREVO ",
            ["Email:ApiKey"] = " clave-de-prueba ",
        }).Build());

        Assert.Equal((EmailOptions.BrevoProvider, "clave-de-prueba", true), (options.Provider, options.ApiKey, options.UsesBrevo));
    }

    [Fact]
    public void Options_ToString_HidesSecrets()
    {
        var options = new EmailOptions(EmailOptions.DefaultFrom, "smtp", 587, "usuario", "clave-smtp", true, null, EmailOptions.BrevoProvider, "clave-api");

        var text = options.ToString();

        Assert.DoesNotContain("clave-smtp", text);
        Assert.DoesNotContain("clave-api", text);
        Assert.Contains("Brevo", text);
    }

    [Fact]
    public async Task PickupTransport_WritesAnEmlFile()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"parquesur-emails-{Guid.NewGuid():N}");
        try
        {
            var options = new EmailOptions(EmailOptions.DefaultFrom, null, 587, null, null, true, folder);

            await new SmtpEmailTransport(options).DeliverAsync(Message with { Subject = "Afiliación aprobada" }, Ct);

            var eml = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(folder, "*.eml")), Ct);
            Assert.Contains("To: juana@parquesur.test", eml);
            Assert.Contains("no-reply@parquesur.test", eml);
            Assert.Contains("text/html", eml);
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData("Juana", "Hola, Juana:")]
    // Nombres guardados antes de las reglas de TextRules: no salen en un email del club
    [InlineData("<a href='https://sitio.com'>Juana</a>", "Hola:")]
    [InlineData("Gana sitio.com", "Hola:")]
    public void Greeting_OnlyWithARealName(string firstName, string expected) =>
        Assert.Equal(expected, EmailTemplates.Greeting(firstName));

    [Fact]
    public void Template_SubjectIsASingleLine() =>
        Assert.Equal("Asunto Bcc: otro@parquesur.test",
            EmailTemplates.Build("a@parquesur.test", "Asunto\r\nBcc: otro@parquesur.test", ["Texto"], null, "Pie").Subject);
}
