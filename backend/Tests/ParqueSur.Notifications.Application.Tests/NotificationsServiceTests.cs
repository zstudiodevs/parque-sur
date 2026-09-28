using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Notifications.Application.Services;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Notifications.Persistence.Exceptions;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Notifications.Application.Tests;

public class NotificationsServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly INotificationsRepository repository = Substitute.For<INotificationsRepository>();
    private readonly INotificationsService service;

    public NotificationsServiceTests()
    {
        service = new NotificationsService(NullLogger<NotificationsService>.Instance, repository);
    }

    private static NotificationDto Notification(DateTime? readAt = null) =>
        new(Guid.NewGuid(), NotificationType.MembershipApproved, "Título", "Cuerpo", "/membership", DateTime.UtcNow, readAt);

    [Fact]
    public async Task GetMine_ReturnsRepositoryPage()
    {
        var page = new PagedResult<NotificationDto>([Notification()], 1, 2, 10);
        repository.GetPage(UserId, true, 2, 10, Arg.Any<CancellationToken>()).Returns(page);

        var result = await service.GetMineAsync(UserId, true, 2, 10, Ct);

        Assert.True(result.IsSuccess);
        Assert.Same(page, result.Value);
    }

    [Fact]
    public async Task GetUnreadCount_WrapsCount()
    {
        repository.CountUnread(UserId, Arg.Any<CancellationToken>()).Returns(7);

        Assert.Equal(new UnreadCountDto(7), (await service.GetUnreadCountAsync(UserId, Ct)).Value);
    }

    [Fact]
    public async Task MarkRead_ReturnsNotification()
    {
        var notification = Notification(DateTime.UtcNow);
        repository.MarkRead(UserId, notification.Id, Arg.Any<CancellationToken>()).Returns(notification);

        Assert.Equal(notification, (await service.MarkReadAsync(UserId, notification.Id, Ct)).Value);
    }

    [Fact]
    public async Task MarkRead_NotFound_ReturnsNotFoundWithCode()
    {
        var id = Guid.NewGuid();
        repository.MarkRead(UserId, id, Arg.Any<CancellationToken>()).ThrowsAsync(new NotificationNotFoundException(id));

        var result = await service.MarkReadAsync(UserId, id, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal((OperationErrorType.NotFound, "NotificationNotFound"), (result.ErrorType, result.ErrorCode));
    }

    [Fact]
    public async Task MarkAllRead_DelegatesToRepository()
    {
        Assert.True((await service.MarkAllReadAsync(UserId, Ct)).Value);

        await repository.Received(1).MarkAllRead(UserId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UnexpectedException_Propagates()
    {
        repository.CountUnread(UserId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Sin conexión"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetUnreadCountAsync(UserId, Ct));
    }
}
