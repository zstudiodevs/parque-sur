using Microsoft.EntityFrameworkCore;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Domain.Exceptions;
using ParqueSur.Notifications.Persistence.Exceptions;

namespace ParqueSur.Notifications.Persistence.Tests;

public class NotificationsRepositoryTests(NotificationsDatabaseFixture fixture) : NotificationsTest(fixture)
{
    private readonly Guid userId = Guid.NewGuid();

    // --- Alta --------------------------------------------------------------------------------------

    [Fact]
    public async Task Add_SavesUnreadWithCreatedAtInUtc()
    {
        var saved = Assert.Single(await Notifications(r => r.Add([New(userId)], Ct)));

        var stored = await Notifications(r => r.GetPage(userId, false, 1, 20, Ct));
        var notification = Assert.Single(stored.Items);
        Assert.Equal(saved, notification);
        Assert.Equal(
            (NotificationType.MembershipApproved, "Tu afiliación fue aprobada", "Ya eres socio de Parque Sur.", "/membership", (DateTime?)null),
            (notification.Type, notification.Title, notification.Body, notification.Link, notification.ReadAt));
        // Se lee marcado como UTC para que el frontend lo reciba con "Z"
        Assert.Equal(DateTimeKind.Utc, notification.CreatedAt.Kind);
        Assert.InRange(notification.CreatedAt, Fixture.Clock.UtcNow.AddSeconds(-1), Fixture.Clock.UtcNow);
    }

    [Fact]
    public async Task Add_Several_KeepsOrderAndRecipients()
    {
        var other = Guid.NewGuid();

        var saved = await Notifications(r => r.Add([New(userId, "Una"), New(other, "Otra")], Ct));

        Assert.Equal(["Una", "Otra"], saved.Select(n => n.Title));
        Assert.Equal("Una", Assert.Single((await Notifications(r => r.GetPage(userId, false, 1, 20, Ct))).Items).Title);
        Assert.Equal("Otra", Assert.Single((await Notifications(r => r.GetPage(other, false, 1, 20, Ct))).Items).Title);
    }

    [Fact]
    public async Task Add_Empty_SavesNothing()
    {
        Assert.Empty(await Notifications(r => r.Add([], Ct)));
        Assert.Equal(0, await Db(db => db.Notifications.CountAsync(Ct)));
    }

    [Fact]
    public async Task Add_Invalid_ThrowsAndSavesNothing()
    {
        await Assert.ThrowsAsync<NotificationLinkInvalidException>(() =>
            Notifications(r => r.Add([New(userId), New(userId) with { Link = "https://otro-sitio.test" }], Ct)));

        Assert.Equal(0, await Db(db => db.Notifications.CountAsync(Ct)));
    }

    // --- Listado -----------------------------------------------------------------------------------

    [Fact]
    public async Task GetPage_NewestFirst_OnlyOwn_Paged()
    {
        await Add(userId, "1", "2", "3");
        await Add(Guid.NewGuid(), "De otro");

        var first = await Notifications(r => r.GetPage(userId, false, 1, 2, Ct));
        var second = await Notifications(r => r.GetPage(userId, false, 2, 2, Ct));

        Assert.Equal((3, 1, 2), (first.Total, first.Page, first.PageSize));
        Assert.Equal(["3", "2"], first.Items.Select(n => n.Title));
        Assert.Equal(["1"], second.Items.Select(n => n.Title));
    }

    [Fact]
    public async Task GetPage_UnreadOnly()
    {
        var saved = await Add(userId, "Leída", "Sin leer");
        await Notifications(r => r.MarkRead(userId, saved[0].Id, Ct));

        var page = await Notifications(r => r.GetPage(userId, true, 1, 20, Ct));

        Assert.Equal((1, "Sin leer"), (page.Total, Assert.Single(page.Items).Title));
    }

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-3, 1000, 1, 100)]
    public async Task GetPage_ClampsPageAndSize(int page, int pageSize, int expectedPage, int expectedSize)
    {
        var result = await Notifications(r => r.GetPage(userId, false, page, pageSize, Ct));

        Assert.Equal((expectedPage, expectedSize), (result.Page, result.PageSize));
    }

    // --- Lectura -----------------------------------------------------------------------------------

    [Fact]
    public async Task MarkRead_SetsReadAtAndUpdatesCount()
    {
        var saved = await Add(userId, "Una", "Otra");

        var read = await Notifications(r => r.MarkRead(userId, saved[0].Id, Ct));

        Assert.NotNull(read.ReadAt);
        Assert.Equal(DateTimeKind.Utc, read.ReadAt.Value.Kind);
        Assert.Equal(1, await Notifications(r => r.CountUnread(userId, Ct)));
    }

    [Fact]
    public async Task MarkRead_Twice_KeepsFirstReadAt()
    {
        var saved = await Add(userId, "Una");
        var first = await Notifications(r => r.MarkRead(userId, saved[0].Id, Ct));
        Fixture.Clock.SetUtcNow(Fixture.Clock.UtcNow.AddHours(1));

        var second = await Notifications(r => r.MarkRead(userId, saved[0].Id, Ct));

        Assert.Equal(first.ReadAt, second.ReadAt);
    }

    [Fact]
    public async Task MarkRead_OfAnotherUser_IsNotFound()
    {
        var saved = await Add(Guid.NewGuid(), "De otro");

        await Assert.ThrowsAsync<NotificationNotFoundException>(() => Notifications(r => r.MarkRead(userId, saved[0].Id, Ct)));
        Assert.Null(await Db(db => db.Notifications.Where(n => n.Id == saved[0].Id).Select(n => n.ReadAt).SingleAsync(Ct)));
    }

    [Fact]
    public async Task MarkRead_Unknown_IsNotFound() =>
        await Assert.ThrowsAsync<NotificationNotFoundException>(() => Notifications(r => r.MarkRead(userId, Guid.NewGuid(), Ct)));

    [Fact]
    public async Task MarkAllRead_OnlyOwnUnread()
    {
        var other = Guid.NewGuid();
        var saved = await Add(userId, "Ya leída", "Una", "Otra");
        await Add(other, "De otro");
        var firstRead = await Notifications(r => r.MarkRead(userId, saved[0].Id, Ct));
        Fixture.Clock.SetUtcNow(Fixture.Clock.UtcNow.AddHours(1));

        Assert.Equal(2, await Notifications(r => r.MarkAllRead(userId, Ct)));

        Assert.Equal(0, await Notifications(r => r.CountUnread(userId, Ct)));
        Assert.Equal(1, await Notifications(r => r.CountUnread(other, Ct)));
        var page = await Notifications(r => r.GetPage(userId, false, 1, 20, Ct));
        Assert.Equal(firstRead.ReadAt, page.Items.Single(n => n.Id == saved[0].Id).ReadAt);
    }

    [Fact]
    public async Task DeleteOld_ReadBeforeTheFirstThreshold_AnyBeforeTheSecond()
    {
        var saved = await Add(userId, "Vieja leída", "Vieja sin leer", "Muy vieja sin leer", "Nueva leída");
        await Notifications(r => r.MarkRead(userId, saved[0].Id, Ct));
        await Notifications(r => r.MarkRead(userId, saved[3].Id, Ct));
        var now = Fixture.Clock.UtcNow;
        await Age(saved[0].Id, now.AddDays(-100));
        await Age(saved[1].Id, now.AddDays(-100));
        await Age(saved[2].Id, now.AddDays(-400));

        Assert.Equal(2, await Notifications(r => r.DeleteOld(now.AddDays(-90), now.AddDays(-365), Ct)));

        var left = await Notifications(r => r.GetPage(userId, false, 1, 20, Ct));
        Assert.Equal(new[] { "Nueva leída", "Vieja sin leer" }.Order(), left.Items.Select(n => n.Title).Order());
    }

    private Task<int> Age(Guid notificationId, DateTime createdAt) =>
        Db(db => db.Notifications.Where(n => n.Id == notificationId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.CreatedAt, createdAt), Ct));

    [Fact]
    public async Task MarkAllRead_NothingUnread_ReturnsZero() =>
        Assert.Equal(0, await Notifications(r => r.MarkAllRead(userId, Ct)));
}
