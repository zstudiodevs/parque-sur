using ParqueSur.Shared.Time;

namespace ParqueSur.Shared.Tests;

public class ClubClockTests
{
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static ClubClock At(string utc) =>
        new(new FixedTimeProvider(DateTimeOffset.Parse(utc, System.Globalization.CultureInfo.InvariantCulture)), ClubClock.FindTimeZone(null));

    [Theory]
    // Argentina es UTC-3: entre las 00:00 y las 03:00 UTC todavía es el día anterior
    [InlineData("2026-09-28T02:59:59Z", "2026-09-27")]
    [InlineData("2026-09-28T03:00:00Z", "2026-09-28")]
    [InlineData("2027-01-01T01:00:00Z", "2026-12-31")]
    [InlineData("2026-09-27T15:00:00Z", "2026-09-27")]
    public void Today_IsTheClubDate(string utc, string expected) =>
        Assert.Equal(DateOnly.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), At(utc).Today);

    [Fact]
    public void UtcNow_IsUtc()
    {
        var now = At("2026-09-27T15:00:00Z").UtcNow;

        Assert.Equal((new DateTime(2026, 9, 27, 15, 0, 0), DateTimeKind.Utc), (now, now.Kind));
    }

    [Fact]
    public void StartOfDayUtc_IsMidnightInTheClub() =>
        Assert.Equal(new DateTime(2026, 9, 27, 3, 0, 0, DateTimeKind.Utc), At("2026-09-27T15:00:00Z").StartOfDayUtc(new DateOnly(2026, 9, 27)));

    [Fact]
    public void ToClubTime_AcceptsUnspecifiedKindAsUtc()
    {
        var local = At("2026-09-27T15:00:00Z").ToClubTime(new DateTime(2026, 10, 1, 1, 0, 0, DateTimeKind.Unspecified));

        Assert.Equal(new DateTime(2026, 9, 30, 22, 0, 0), local);
    }

    [Fact]
    public void FindTimeZone_DefaultsToArgentina()
    {
        var zone = ClubClock.FindTimeZone(null);

        Assert.Equal(TimeSpan.FromHours(-3), zone.GetUtcOffset(new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(zone, ClubClock.FindTimeZone(" "));
    }

    [Fact]
    public void FindTimeZone_Unknown_Throws() =>
        Assert.Throws<TimeZoneNotFoundException>(() => ClubClock.FindTimeZone("Marte/Olympus"));
}
