using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Los hechos del negocio llevan el instante del reloj del club; la evolución del panel agrupa por mes del club.</summary>
public class ClockTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    [Fact]
    public async Task LifecycleDates_ComeFromTheClock()
    {
        var plan = await CreatePlan();
        var requestedAt = new DateTime(2026, 9, 10, 13, 0, 0, DateTimeKind.Utc);
        Fixture.Clock.SetUtcNow(requestedAt);
        var membership = await Request(plan.Id);
        var approvedAt = new DateTime(2026, 9, 12, 18, 30, 0, DateTimeKind.Utc);
        Fixture.Clock.SetUtcNow(approvedAt);

        var approved = await Approve(membership.Id);

        // El reloj de los tests avanza 1 ms por lectura
        var tolerance = TimeSpan.FromSeconds(1);
        Assert.Equal(requestedAt, approved.RequestedAt, tolerance);
        Assert.Equal(requestedAt, approved.Members[0].JoinedAt, tolerance);
        Assert.Equal(approvedAt, approved.ReviewedAt!.Value, tolerance);
        Assert.Equal(approvedAt, (await Db(db => db.Members.Select(m => m.ApprovedAt).SingleAsync()))!.Value, tolerance);
    }

    [Fact]
    public async Task GetTrends_GroupsByClubMonth()
    {
        var plan = await CreatePlan();
        // 01/10 a las 01:00 UTC = 30/09 a las 22:00 en Argentina: cuenta en septiembre
        Fixture.Clock.SetUtcNow(new DateTime(2026, 10, 1, 1, 0, 0, DateTimeKind.Utc));
        await CreateApproved(plan.Id);
        // 01/10 a las 04:00 UTC = 01/10 a la 01:00 en Argentina: cuenta en octubre
        Fixture.Clock.SetUtcNow(new DateTime(2026, 10, 1, 4, 0, 0, DateTimeKind.Utc));
        await CreateApproved(plan.Id);

        var trends = await Memberships(r => r.GetTrends(2, 90, CancellationToken.None));

        Assert.Equal([("2026-09", 1), ("2026-10", 1)], trends.Months.Select(m => (m.Month, m.NewMemberships)));
    }

    [Fact]
    public async Task GetTrends_CurrentMonthIsTheClubMonth()
    {
        // 01/11 a las 02:00 UTC: en Argentina todavía es 31/10
        Fixture.Clock.SetUtcNow(new DateTime(2026, 11, 1, 2, 0, 0, DateTimeKind.Utc));

        var trends = await Memberships(r => r.GetTrends(1, 90, CancellationToken.None));

        Assert.Equal("2026-10", Assert.Single(trends.Months).Month);
    }

    [Fact]
    public async Task EndCoachAssignment_UsesTheClubDate()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        await CreateApproved(plan.Id, userId);
        var assignment = await Coaches(r => r.Assign(userId, Guid.NewGuid(), Guid.NewGuid(), CoachRole.HeadCoach, new DateOnly(2026, 9, 1), CancellationToken.None));
        // 28/09 a las 02:00 UTC: en Argentina es 27/09, así que el último día es el 26
        Fixture.Clock.SetUtcNow(new DateTime(2026, 9, 28, 2, 0, 0, DateTimeKind.Utc));

        await Coaches(r => r.End(assignment.Id, CancellationToken.None));

        Assert.Equal(new DateOnly(2026, 9, 26), await Db(db => db.CoachAssignments.Select(c => c.To).SingleAsync()));
    }
}
