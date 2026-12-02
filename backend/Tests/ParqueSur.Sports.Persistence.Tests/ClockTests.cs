using Microsoft.EntityFrameworkCore;
using ParqueSur.Sports.Contracts.Dtos;

namespace ParqueSur.Sports.Persistence.Tests;

/// <summary>Auditoría con el reloj del club y vigencias según el día en Argentina (no en UTC).</summary>
public class ClockTests(SportsDatabaseFixture fixture) : SportsTest(fixture)
{
    // Tipo anónimo y no tupla: Npgsql traduce una tupla a un ROW(...) de PostgreSQL, que no lee como ValueTuple
    private async Task<(DateTime CreatedAt, DateTime UpdatedAt)> Audit(Guid sportId)
    {
        var audit = await Db(db => db.Sports.Where(s => s.Id == sportId).Select(s => new { s.CreatedAt, s.UpdatedAt }).SingleAsync());
        return (audit.CreatedAt, audit.UpdatedAt);
    }

    [Fact]
    public async Task Create_StampsCreatedAndUpdatedAtWithTheClock()
    {
        var before = Fixture.Clock.UtcNow;

        var sport = await CreateSport();

        var (createdAt, updatedAt) = await Audit(sport.Id);
        Assert.InRange(createdAt, before, Fixture.Clock.UtcNow);
        Assert.Equal(createdAt, updatedAt);
    }

    [Fact]
    public async Task Update_OnlyMovesUpdatedAt()
    {
        var sport = await CreateSport();
        var (createdAt, _) = await Audit(sport.Id);
        Fixture.Clock.SetUtcNow(createdAt.AddHours(2));

        await Repository(r => r.UpdateSport(sport.Id, new UpdateSportRequest("Hockey sobre césped"), CancellationToken.None));

        var (createdAfter, updatedAfter) = await Audit(sport.Id);
        Assert.Equal(createdAt, createdAfter);
        Assert.Equal(createdAt.AddHours(2), updatedAfter, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task NewFee_BecomesCurrentAtClubMidnightNotUtcMidnight()
    {
        var sport = await CreateSport();
        await AddFee(sport.Id, 1000, new DateOnly(2026, 9, 1));
        await AddFee(sport.Id, 1500, new DateOnly(2026, 9, 28));

        // 28/09 a las 01:00 UTC: en Argentina todavía son las 22:00 del 27
        Fixture.Clock.SetUtcNow(new DateTime(2026, 9, 28, 1, 0, 0, DateTimeKind.Utc));
        var beforeMidnight = await Repository(r => r.GetSport(sport.Id, false, CancellationToken.None));
        Fixture.Clock.SetUtcNow(new DateTime(2026, 9, 28, 3, 0, 0, DateTimeKind.Utc));
        var afterMidnight = await Repository(r => r.GetSport(sport.Id, false, CancellationToken.None));

        Assert.Equal((1000m, 1500m), (beforeMidnight.CurrentFee!.Amount, afterMidnight.CurrentFee!.Amount));
    }

    [Fact]
    public async Task RemoveFee_StartingTomorrowInTheClub_IsStillAllowedLateAtNight()
    {
        var sport = await CreateSport();
        var fee = await AddFee(sport.Id, 1500, new DateOnly(2026, 9, 28));
        Fixture.Clock.SetUtcNow(new DateTime(2026, 9, 28, 2, 30, 0, DateTimeKind.Utc));

        await Repository(r => r.RemoveFee(sport.Id, fee.Id, CancellationToken.None));

        Assert.Empty(await Repository(r => r.GetFees(sport.Id, CancellationToken.None)));
    }
}
