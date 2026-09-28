using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Notifications.Application.Publishing;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Notifications.Domain.Exceptions;

namespace ParqueSur.Notifications.Application.Tests;

public class NotificationPublisherTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly INotificationsRepository repository = Substitute.For<INotificationsRepository>();
    private readonly INotificationPusher pusher = Substitute.For<INotificationPusher>();
    private readonly NotificationPublisher publisher;

    public NotificationPublisherTests()
    {
        publisher = new NotificationPublisher(NullLogger<NotificationPublisher>.Instance, repository, pusher);
        // Como el real: devuelve lo guardado en el mismo orden
        repository.Add(Arg.Any<IReadOnlyCollection<NewNotification>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<NotificationDto>)[.. call.Arg<IReadOnlyCollection<NewNotification>>().Select(Saved)]);
    }

    private static NewNotification New(Guid userId, string title = "Título") =>
        new(userId, NotificationType.MembershipApproved, title, "Cuerpo", "/membership");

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
}
