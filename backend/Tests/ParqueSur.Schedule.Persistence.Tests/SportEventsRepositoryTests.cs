using Microsoft.EntityFrameworkCore;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Schedule.Domain.Exceptions;
using ParqueSur.Schedule.Persistence.Exceptions;

namespace ParqueSur.Schedule.Persistence.Tests;

public class SportEventsRepositoryTests(ScheduleDatabaseFixture fixture) : ScheduleTest(fixture)
{
    private static readonly Guid Hockey = Guid.NewGuid();
    private static readonly Guid Football = Guid.NewGuid();
    private static readonly Guid Sub14 = Guid.NewGuid();
    private static readonly Guid Primera = Guid.NewGuid();

    private Task<T> Events<T>(Func<ISportEventsRepository, Task<T>> action) => Fixture.Run(action);

    private SportEventDetails EventDetails(int inDays = 10, string title = "Torneo de verano", params Guid[] categories) =>
        new(categories, title, "Traer vianda", Fixture.Clock.UtcNow.AddDays(inDays), Fixture.Clock.UtcNow.AddDays(inDays).AddHours(5), "Club Náutico");

    private Task<SportEventDataDto> Create(Guid? sportId = null, int inDays = 10, params Guid[] categories) =>
        Events(r => r.Create(sportId ?? Hockey, EventDetails(inDays, categories: categories), CoachId, Ct));

    [Fact]
    public async Task Create_PersistsWithCategories()
    {
        var created = await Create(categories: [Sub14, Primera]);

        var stored = await Events(r => r.Get(created.Id, Ct));

        Assert.Equal(
            (Hockey, "Torneo de verano", "Traer vianda", "Club Náutico", SportEventStatus.Scheduled, CoachId),
            (stored.SportId, stored.Title, stored.Description, stored.Location, stored.Status, stored.CreatedByUserId));
        Assert.Equal(new[] { Sub14, Primera }.Order(), stored.CategoryIds.Order());
        Assert.Equal(DateTimeKind.Utc, stored.StartsAt.Kind);
        Assert.Empty(stored.Responses);
    }

    [Fact]
    public async Task Get_Unknown_Throws() =>
        await Assert.ThrowsAsync<SportEventNotFoundException>(() => Events(r => r.Get(Guid.NewGuid(), Ct)));

    [Fact]
    public async Task Update_ReplacesCategoriesAndData()
    {
        var created = await Create(categories: [Sub14, Primera]);

        var updated = await Events(r => r.Update(created.Id, EventDetails(12, "Encuentro", Primera), Ct));

        Assert.Equal("Encuentro", updated.Title);
        Assert.Equal([Primera], updated.CategoryIds);
        Assert.Equal(1, await Db(db => db.SportEventCategories.CountAsync(Ct)));
    }

    [Fact]
    public async Task Cancel_MarksAsCancelled()
    {
        var created = await Create();

        var cancelled = await Events(r => r.Cancel(created.Id, Ct));

        Assert.Equal(SportEventStatus.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.CancelledAt);
        await Assert.ThrowsAsync<SportEventCancelledException>(() => Events(r => r.Cancel(created.Id, Ct)));
    }

    [Fact]
    public async Task Respond_StoresAndUpdatesTheResponse()
    {
        var created = await Create();
        var member = Guid.NewGuid();
        var parent = Guid.NewGuid();

        await Events(r => r.Respond(created.Id, member, CallupResponse.Confirmed, parent, Ct));
        var updated = await Events(r => r.Respond(created.Id, member, CallupResponse.Declined, parent, Ct));

        var response = Assert.Single(updated.Responses);
        Assert.Equal((member, CallupResponse.Declined, parent), (response.MemberId, response.Response, response.RespondedByUserId));
        Assert.Equal(1, await Db(db => db.SportEventResponses.CountAsync(Ct)));
    }

    [Fact]
    public async Task GetBySport_FromDate_OrderedByStart()
    {
        var later = await Create(inDays: 20);
        var sooner = await Create(inDays: 5);
        await Create(Football);

        var result = await Events(r => r.GetBySport(Hockey, Fixture.Clock.UtcNow, Ct));
        var fromLater = await Events(r => r.GetBySport(Hockey, Fixture.Clock.UtcNow.AddDays(10), Ct));

        Assert.Equal([sooner.Id, later.Id], result.Select(e => e.Id));
        Assert.Equal([later.Id], fromLater.Select(e => e.Id));
    }

    [Fact]
    public async Task GetUpcoming_ManagedSportsAndEventsForThePlayersCategories()
    {
        var wholeHockey = await Create();
        var forSub14 = await Create(inDays: 11, categories: [Sub14]);
        var forPrimera = await Create(inDays: 12, categories: [Primera]);
        var football = await Create(Football, inDays: 13);

        var player = await Events(r => r.GetUpcoming([], [(Hockey, Sub14)], Fixture.Clock.UtcNow, Ct));
        var committee = await Events(r => r.GetUpcoming([Hockey], [], Fixture.Clock.UtcNow, Ct));
        var both = await Events(r => r.GetUpcoming([Football], [(Hockey, Primera)], Fixture.Clock.UtcNow, Ct));

        Assert.Equal([wholeHockey.Id, forSub14.Id], player.Select(e => e.Id));
        Assert.Equal([wholeHockey.Id, forSub14.Id, forPrimera.Id], committee.Select(e => e.Id));
        Assert.Equal([wholeHockey.Id, forPrimera.Id, football.Id], both.Select(e => e.Id));
        Assert.Empty(await Events(r => r.GetUpcoming([], [], Fixture.Clock.UtcNow, Ct)));
    }
}
