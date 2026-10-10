using Microsoft.EntityFrameworkCore;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Exceptions;
using ParqueSur.Schedule.Persistence.Exceptions;

namespace ParqueSur.Schedule.Persistence.Tests;

public class MatchesRepositoryTests(ScheduleDatabaseFixture fixture) : ScheduleTest(fixture)
{
    private readonly Guid juana = Guid.NewGuid();
    private readonly Guid lucia = Guid.NewGuid();

    // --- Alta y lectura ----------------------------------------------------------------------------

    [Fact]
    public async Task Create_PersistsMatchWithCallups()
    {
        var categoryId = Guid.NewGuid();
        var created = await CreateMatch(categoryId, 7, juana, lucia);

        var stored = await Matches(r => r.Get(created.Id, Ct));

        Assert.Equal(
            (categoryId, "Club Atlético", true, "Cancha 1", MatchStatus.Scheduled, CoachId),
            (stored.CategoryId, stored.Opponent, stored.IsHome, stored.Location, stored.Status, stored.CreatedByUserId));
        Assert.Equal(created.StartsAt, stored.StartsAt);
        // Se lee marcado como UTC para que el frontend lo reciba con "Z"
        Assert.Equal(DateTimeKind.Utc, stored.StartsAt.Kind);
        Assert.Equal(new[] { juana, lucia }.Order(), stored.Callups.Select(c => c.MemberId).Order());
        Assert.All(stored.Callups, c => Assert.Equal(CallupResponse.Pending, c.Response));
    }

    [Fact]
    public async Task Get_Unknown_Throws() =>
        await Assert.ThrowsAsync<MatchNotFoundException>(() => Matches(r => r.Get(Guid.NewGuid(), Ct)));

    [Fact]
    public async Task Create_Invalid_ThrowsAndSavesNothing()
    {
        await Assert.ThrowsAsync<MatchStartsInPastException>(() =>
            Matches(r => r.Create(Guid.NewGuid(), Guid.NewGuid(), Details(-1), [], CoachId, Ct)));

        Assert.Equal(0, await Db(db => db.Matches.CountAsync(Ct)));
    }

    [Fact]
    public async Task GetByCategory_FromDate_OrderedByStart()
    {
        var categoryId = Guid.NewGuid();
        var later = await CreateMatch(categoryId, 14);
        var sooner = await CreateMatch(categoryId, 3);
        await CreateMatch(inDays: 5);
        // Un partido ya jugado: se mueve al pasado directamente en la BD
        var past = await CreateMatch(categoryId, 1);
        await Db(db => db.Matches.Where(m => m.Id == past.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.StartsAt, Fixture.Clock.UtcNow.AddDays(-3)), Ct));

        var upcoming = await Matches(r => r.GetByCategory(categoryId, Fixture.Clock.UtcNow, Ct));
        var all = await Matches(r => r.GetByCategory(categoryId, null, Ct));

        Assert.Equal([sooner.Id, later.Id], upcoming.Select(m => m.Id));
        Assert.Equal([past.Id, sooner.Id, later.Id], all.Select(m => m.Id));
    }

    [Fact]
    public async Task GetUpcoming_ByCalledMemberOrCoachedCategory()
    {
        var coached = Guid.NewGuid();
        var called = await CreateMatch(inDays: 3, called: juana);
        var ofCategory = await CreateMatch(coached, 5);
        await CreateMatch(inDays: 4, called: lucia);

        var upcoming = await Matches(r => r.GetUpcoming([juana], [coached], Fixture.Clock.UtcNow, Ct));

        Assert.Equal([called.Id, ofCategory.Id], upcoming.Select(m => m.Id));
    }

    [Fact]
    public async Task GetUpcoming_NothingToLookFor_ReturnsEmpty()
    {
        await CreateMatch(called: juana);

        Assert.Empty(await Matches(r => r.GetUpcoming([], [], Fixture.Clock.UtcNow, Ct)));
    }

    // --- Cambios -----------------------------------------------------------------------------------

    [Fact]
    public async Task Update_PersistsDetails()
    {
        var match = await CreateMatch(called: juana);

        await Matches(r => r.Update(match.Id, Details(10, "Otro club") with { IsHome = false, Location = null }, Ct));

        var stored = await Matches(r => r.Get(match.Id, Ct));
        Assert.Equal(("Otro club", false, (string?)null), (stored.Opponent, stored.IsHome, stored.Location));
    }

    [Fact]
    public async Task SetCallups_KeepsResponsesAndDeletesRemoved()
    {
        var match = await CreateMatch(called: [juana, lucia]);
        await Matches(r => r.Respond(match.Id, juana, CallupResponse.Confirmed, null, juana, Ct));
        var tomas = Guid.NewGuid();

        await Matches(r => r.SetCallups(match.Id, [juana, tomas], Ct));

        var stored = await Matches(r => r.Get(match.Id, Ct));
        Assert.Equal(
            [(juana, CallupResponse.Confirmed), (tomas, CallupResponse.Pending)],
            stored.Callups.OrderBy(c => c.MemberId == juana ? 0 : 1).Select(c => (c.MemberId, c.Response)));
        Assert.Equal(2, await Db(db => db.Callups.CountAsync(Ct)));
    }

    [Fact]
    public async Task Cancel_PersistsStatus()
    {
        var match = await CreateMatch(called: juana);

        await Matches(r => r.Cancel(match.Id, Ct));

        var stored = await Matches(r => r.Get(match.Id, Ct));
        Assert.Equal(MatchStatus.Cancelled, stored.Status);
        Assert.NotNull(stored.CancelledAt);
    }

    [Fact]
    public async Task Respond_PersistsResponse()
    {
        var match = await CreateMatch(called: lucia);
        var holder = Guid.NewGuid();

        await Matches(r => r.Respond(match.Id, lucia, CallupResponse.Declined, "Está enferma", holder, Ct));

        var callup = Assert.Single((await Matches(r => r.Get(match.Id, Ct))).Callups);
        Assert.Equal(
            (CallupResponse.Declined, (Guid?)holder, "Está enferma"),
            (callup.Response, callup.RespondedByUserId, callup.Note));
        Assert.Equal(DateTimeKind.Utc, callup.RespondedAt!.Value.Kind);
    }

    [Fact]
    public async Task Respond_NotCalled_Throws()
    {
        var match = await CreateMatch(called: juana);

        await Assert.ThrowsAsync<MemberNotCalledException>(() =>
            Matches(r => r.Respond(match.Id, lucia, CallupResponse.Confirmed, null, lucia, Ct)));
    }

    // --- Recordatorios -----------------------------------------------------------------------------

    [Fact]
    public async Task GetDueForReminder_ScheduledNotRemindedInRange()
    {
        var inRange = await CreateMatch(inDays: 1, called: juana);
        var reminded = await CreateMatch(inDays: 1, called: juana);
        var cancelled = await CreateMatch(inDays: 1, called: juana);
        await CreateMatch(inDays: 5, called: juana);
        await Matches(r => r.MarkReminded(reminded.Id, Ct));
        await Matches(r => r.Cancel(cancelled.Id, Ct));

        var due = await Matches(r => r.GetDueForReminder(Fixture.Clock.UtcNow, Fixture.Clock.UtcNow.AddDays(2), Ct));

        Assert.Equal([inRange.Id], due.Select(m => m.Id));
    }

    [Fact]
    public async Task MarkReminded_KeepsTheFirstInstant()
    {
        var match = await CreateMatch(inDays: 1);
        await Matches(r => r.MarkReminded(match.Id, Ct));
        var first = await Db(db => db.Matches.Where(m => m.Id == match.Id).Select(m => m.ReminderSentAt).SingleAsync(Ct));

        await Matches(r => r.MarkReminded(match.Id, Ct));

        Assert.NotNull(first);
        Assert.Equal(first, await Db(db => db.Matches.Where(m => m.Id == match.Id).Select(m => m.ReminderSentAt).SingleAsync(Ct)));
    }

    [Fact]
    public async Task Change_Unknown_Throws() =>
        await Assert.ThrowsAsync<MatchNotFoundException>(() => Matches(r => r.Cancel(Guid.NewGuid(), Ct)));
}
