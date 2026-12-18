using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Notifications.Application.Publishing;
using ParqueSur.Notifications.Application.WhatsApp;
using ParqueSur.Notifications.Contracts.Channels;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Notifications.Contracts.WhatsApp;
using ParqueSur.Notifications.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Notifications.Application.Tests;

public class NotificationPublisherTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly INotificationsRepository repository = Substitute.For<INotificationsRepository>();
    private readonly INotificationPusher pusher = Substitute.For<INotificationPusher>();
    private readonly IUserDirectory users = Substitute.For<IUserDirectory>();
    private readonly IEmailSender email = Substitute.For<IEmailSender>();
    private readonly WhatsAppQueue whatsApp = new();
    private readonly NotificationPublisher publisher;

    public NotificationPublisherTests()
    {
        publisher = Publisher(new NotificationChannels(Email: true, WhatsApp: true));
        // Como el real: devuelve lo guardado en el mismo orden
        repository.Add(Arg.Any<IReadOnlyCollection<NewNotification>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<NotificationDto>)[.. call.Arg<IReadOnlyCollection<NewNotification>>().Select(Saved)]);
    }

    private NotificationPublisher Publisher(NotificationChannels channels) => new(
        NullLogger<NotificationPublisher>.Instance, repository, pusher, users, email, whatsApp, channels, new AppUrls("https://club.test/"));

    private static NewNotification New(
        Guid userId, string title = "Título", bool sendEmail = false, string? link = "/membership", bool sendWhatsApp = false) =>
        new(userId, NotificationType.MembershipApproved, title, "Cuerpo", link, sendEmail, sendWhatsApp);

    private static UserSummaryDto User(Guid id, string firstName, string? phone = null, bool whatsAppConsent = false) =>
        new(id, firstName, "Pérez", $"{firstName.ToLowerInvariant()}@parquesur.test", new DateOnly(1990, 1, 1), Gender.Female, phone, whatsAppConsent);

    private List<WhatsAppMessage> QueuedWhatsApp()
    {
        List<WhatsAppMessage> messages = [];
        while (whatsApp.Reader.TryRead(out var message))
            messages.Add(message);
        return messages;
    }

    // Como el real: devuelve solo los pedidos que existen
    private void GivenUsers(params UserSummaryDto[] existing) =>
        users.GetByIds(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<UserSummaryDto>)[.. existing.Where(u => call.Arg<IEnumerable<Guid>>().Contains(u.Id))]);

    private static NotificationDto Saved(NewNotification n) =>
        new(Guid.NewGuid(), n.Type, n.Title, n.Body, n.Link, DateTime.UtcNow, null);

    [Fact]
    public async Task Publish_SavesThenPushesEachToItsUser()
    {
        var juana = Guid.NewGuid();
        var pedro = Guid.NewGuid();

        await publisher.PublishAsync([New(juana, "Para Juana"), New(pedro, "Para Pedro")], Ct);

        Received.InOrder(() =>
        {
            repository.Add(Arg.Any<IReadOnlyCollection<NewNotification>>(), Arg.Any<CancellationToken>());
            pusher.PushAsync(juana, Arg.Is<NotificationDto>(n => n.Title == "Para Juana"), Arg.Any<CancellationToken>());
            pusher.PushAsync(pedro, Arg.Is<NotificationDto>(n => n.Title == "Para Pedro"), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Publish_Empty_DoesNothing()
    {
        await publisher.PublishAsync([], Ct);

        await repository.DidNotReceiveWithAnyArgs().Add(default!, Ct);
        await pusher.DidNotReceiveWithAnyArgs().PushAsync(default, default!, Ct);
    }

    [Fact]
    public async Task Publish_SaveFails_DoesNotThrowNorPush()
    {
        repository.Add(Arg.Any<IReadOnlyCollection<NewNotification>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new NotificationTitleNullOrEmptyException(""));

        await publisher.PublishAsync([New(Guid.NewGuid())], Ct);

        await pusher.DidNotReceiveWithAnyArgs().PushAsync(default, default!, Ct);
    }

    [Fact]
    public async Task Publish_DatabaseDown_DoesNotThrow()
    {
        repository.Add(Arg.Any<IReadOnlyCollection<NewNotification>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Sin conexión"));

        await publisher.PublishAsync([New(Guid.NewGuid())], Ct);
    }

    [Fact]
    public async Task Publish_PushFails_ContinuesWithTheRest()
    {
        var juana = Guid.NewGuid();
        var pedro = Guid.NewGuid();
        pusher.PushAsync(juana, Arg.Any<NotificationDto>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Conexión cerrada"));

        await publisher.PublishAsync([New(juana), New(pedro)], Ct);

        await pusher.Received(1).PushAsync(pedro, Arg.Any<NotificationDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publish_Cancelled_Propagates()
    {
        repository.Add(Arg.Any<IReadOnlyCollection<NewNotification>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() => publisher.PublishAsync([New(Guid.NewGuid())], Ct));
    }

    [Fact]
    public async Task Publish_WithoutSendEmail_DoesNotEmail()
    {
        await publisher.PublishAsync([New(Guid.NewGuid())], Ct);

        await users.DidNotReceiveWithAnyArgs().GetByIds(default!, Ct);
        await email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
    }

    [Fact]
    public async Task Publish_SendEmail_QueuesEmailToTheUserWithTheLink()
    {
        var juana = User(Guid.NewGuid(), "Juana");
        GivenUsers(juana);

        await publisher.PublishAsync([New(juana.Id, "Afiliación aprobada", sendEmail: true)], Ct);

        await email.Received(1).SendAsync(
            Arg.Is<EmailMessage>(m =>
                m.To == "juana@parquesur.test"
                && m.Subject == "Afiliación aprobada"
                && m.TextBody.Contains("Hola, Juana:")
                && m.TextBody.Contains("Cuerpo")
                && m.TextBody.Contains("https://club.test/membership")
                && m.HtmlBody!.Contains("href=\"https://club.test/membership\"")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publish_SendEmail_OnlyThoseThatAskForIt()
    {
        var juana = User(Guid.NewGuid(), "Juana");
        var pedro = User(Guid.NewGuid(), "Pedro");
        GivenUsers(juana, pedro);

        await publisher.PublishAsync([New(juana.Id, sendEmail: true), New(pedro.Id)], Ct);

        await email.Received(1).SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
        await email.Received(1).SendAsync(Arg.Is<EmailMessage>(m => m.To == juana.Email), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publish_SendEmail_WithoutLink_HasNoButton()
    {
        var juana = User(Guid.NewGuid(), "Juana");
        GivenUsers(juana);

        await publisher.PublishAsync([New(juana.Id, sendEmail: true, link: null)], Ct);

        await email.Received(1).SendAsync(Arg.Is<EmailMessage>(m => !m.HtmlBody!.Contains("href")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publish_SendEmail_UnknownUser_IsSkipped()
    {
        var juana = User(Guid.NewGuid(), "Juana");
        GivenUsers(juana);

        await publisher.PublishAsync([New(Guid.NewGuid(), sendEmail: true), New(juana.Id, sendEmail: true)], Ct);

        await email.Received(1).SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
        await email.Received(1).SendAsync(Arg.Is<EmailMessage>(m => m.To == juana.Email), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publish_SendEmail_DirectoryFails_DoesNotThrow()
    {
        users.GetByIds(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Sin conexión"));

        await publisher.PublishAsync([New(Guid.NewGuid(), sendEmail: true)], Ct);

        await pusher.ReceivedWithAnyArgs(1).PushAsync(default, default!, Ct);
    }

    [Fact]
    public async Task Publish_SendEmail_SaveFails_DoesNotEmail()
    {
        repository.Add(Arg.Any<IReadOnlyCollection<NewNotification>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Sin conexión"));

        await publisher.PublishAsync([New(Guid.NewGuid(), sendEmail: true)], Ct);

        await email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
    }

    // --- Canales ------------------------------------------------------------------------------------------

    [Fact]
    public async Task Publish_ChannelsOff_OnlyTheApp()
    {
        var juana = User(Guid.NewGuid(), "Juana", "+5491123456789", whatsAppConsent: true);
        GivenUsers(juana);

        await Publisher(new NotificationChannels(Email: false, WhatsApp: false))
            .PublishAsync([New(juana.Id, sendEmail: true, sendWhatsApp: true)], Ct);

        await pusher.ReceivedWithAnyArgs(1).PushAsync(default, default!, Ct);
        // Ni siquiera busca a los usuarios: nada sale de la app
        await users.DidNotReceiveWithAnyArgs().GetByIds(default!, Ct);
        await email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
        Assert.Empty(QueuedWhatsApp());
    }

    [Fact]
    public async Task Publish_SendWhatsApp_WithConsentAndPhone_GoesByWhatsAppInsteadOfEmail()
    {
        var juana = User(Guid.NewGuid(), "Juana", "+5491123456789", whatsAppConsent: true);
        GivenUsers(juana);

        await publisher.PublishAsync([New(juana.Id, "Cuota de noviembre", sendEmail: true, sendWhatsApp: true)], Ct);

        var message = Assert.Single(QueuedWhatsApp());
        Assert.Equal("+5491123456789", message.To);
        Assert.Equal("Hola, Juana.\n\n*Cuota de noviembre*\n\nCuerpo\n\nVer en Parque Sur: https://club.test/membership", message.Text);
        await email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
    }

    [Theory]
    [InlineData("+5491123456789", false)]
    [InlineData(null, true)]
    public async Task Publish_SendWhatsApp_WithoutConsentOrPhone_FallsBackToEmail(string? phone, bool consent)
    {
        var juana = User(Guid.NewGuid(), "Juana", phone, consent);
        GivenUsers(juana);

        await publisher.PublishAsync([New(juana.Id, sendEmail: true, sendWhatsApp: true)], Ct);

        Assert.Empty(QueuedWhatsApp());
        await email.Received(1).SendAsync(Arg.Is<EmailMessage>(m => m.To == juana.Email), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publish_SendWhatsApp_ChannelOff_FallsBackToEmail()
    {
        var juana = User(Guid.NewGuid(), "Juana", "+5491123456789", whatsAppConsent: true);
        GivenUsers(juana);

        await Publisher(new NotificationChannels(Email: true, WhatsApp: false))
            .PublishAsync([New(juana.Id, sendEmail: true, sendWhatsApp: true)], Ct);

        Assert.Empty(QueuedWhatsApp());
        await email.Received(1).SendAsync(Arg.Is<EmailMessage>(m => m.To == juana.Email), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publish_SendWhatsAppOnly_WithoutConsent_NoEmail()
    {
        var juana = User(Guid.NewGuid(), "Juana", "+5491123456789");
        GivenUsers(juana);

        await publisher.PublishAsync([New(juana.Id, sendWhatsApp: true)], Ct);

        Assert.Empty(QueuedWhatsApp());
        await email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
    }

    [Fact]
    public async Task Publish_SendEmail_EmailChannelOff_NoEmail()
    {
        GivenUsers(User(Guid.NewGuid(), "Juana"));

        await Publisher(new NotificationChannels(Email: false, WhatsApp: true)).PublishAsync([New(Guid.NewGuid(), sendEmail: true)], Ct);

        await email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
    }

    [Fact]
    public void WhatsAppText_WithoutLink_EndsWithTheBody() =>
        Assert.Equal("Hola, Pedro.\n\n*Título*\n\nCuerpo", NotificationPublisher.WhatsAppText("Pedro", New(Guid.NewGuid(), link: null), null));

    [Fact]
    public void WhatsAppText_WithAnUnsafeName_GreetsWithoutIt() =>
        Assert.StartsWith("Hola.\n\n", NotificationPublisher.WhatsAppText("Gana sitio.com", New(Guid.NewGuid(), link: null), null));
}
