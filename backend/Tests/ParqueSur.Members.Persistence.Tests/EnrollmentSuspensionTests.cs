using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Suspender una afiliación suspende sus inscripciones; el panel y los conteos no las cuentan.</summary>
public class EnrollmentSuspensionTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    /// <summary>Afiliación activa con una inscripción activa (hockey) y una pendiente (fútbol) del titular.</summary>
    private async Task<(MembershipDto Membership, EnrollmentCategoryDto Hockey, EnrollmentCategoryDto Football)> MembershipWithEnrollments()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var hockey = Category();
        var football = Category();
        await Enroll(membership.Id, membership.Members[0].Id, hockey, byAdmin: true);
        await Enroll(membership.Id, membership.Members[0].Id, football, byAdmin: false);
        return (membership, hockey, football);
    }

    // Tipo anónimo y no tupla: Npgsql traduce una tupla a un ROW(...) de PostgreSQL, que no lee como ValueTuple
    private async Task<List<(EnrollmentStatus Status, EnrollmentStatus? From)>> StoredEnrollments()
    {
        var stored = await Db(db => db.Enrollments.AsNoTracking()
            .OrderBy(e => e.RequestedAt)
            .Select(e => new { e.Status, e.SuspendedFromStatus })
            .ToListAsync());
        return [.. stored.Select(e => (e.Status, e.SuspendedFromStatus))];
    }

    [Fact]
    public async Task Suspend_PersistsSuspendedEnrollmentsWithPreviousStatus()
    {
        var (membership, _, _) = await MembershipWithEnrollments();

        var suspended = await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        Assert.All(suspended.Members[0].Enrollments, e => Assert.Equal(EnrollmentStatus.Suspended, e.Status));
        Assert.Equal(
            [(EnrollmentStatus.Suspended, EnrollmentStatus.Active), (EnrollmentStatus.Suspended, EnrollmentStatus.Pending)],
            await StoredEnrollments());
    }

    [Fact]
    public async Task Reactivate_PersistsPreviousStatuses()
    {
        var (membership, _, _) = await MembershipWithEnrollments();
        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        await Memberships(r => r.Reactivate(membership.Id, CancellationToken.None));

        Assert.Equal(
            [(EnrollmentStatus.Active, (EnrollmentStatus?)null), (EnrollmentStatus.Pending, null)],
            await StoredEnrollments());
    }

    [Fact]
    public async Task GetStats_CountsPendingEnrollmentsOfActiveMembershipsOnly()
    {
        var (suspended, _, _) = await MembershipWithEnrollments();
        await Memberships(r => r.Suspend(suspended.Id, CancellationToken.None));
        await MembershipWithEnrollmentsOfAnotherHolder();

        var stats = await Memberships(r => r.GetStats(CancellationToken.None));

        Assert.Equal((1, 1), (stats.PendingEnrollments, stats.SuspendedMemberships));
    }

    private async Task MembershipWithEnrollmentsOfAnotherHolder()
    {
        var plan = await Plans(r => r.GetPlans(includeAll: true, CancellationToken.None));
        var membership = await CreateApproved(plan[0].Id);
        await Enroll(membership.Id, membership.Members[0].Id, byAdmin: false);
    }

    [Fact]
    public async Task EnrollmentCounts_DoNotCountSuspended()
    {
        var (membership, hockey, football) = await MembershipWithEnrollments();
        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        Assert.Empty(await Memberships(r => r.GetEnrollmentCounts(hockey.SportId, CancellationToken.None)));
        Assert.Empty(await Memberships(r => r.GetAllEnrollmentCounts(CancellationToken.None)));
        Assert.Empty((await Memberships(r => r.GetRevenueCounts(CancellationToken.None))).ActiveEnrollmentsBySport);
        Assert.Equal(0, (await Memberships(r => r.SearchEnrollments(EnrollmentStatus.Pending, football.SportId, 1, 20, CancellationToken.None))).Total);
    }

    [Fact]
    public async Task SearchEnrollments_FiltersSuspended()
    {
        var (membership, _, _) = await MembershipWithEnrollments();
        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        var result = await Memberships(r => r.SearchEnrollments(EnrollmentStatus.Suspended, null, 1, 20, CancellationToken.None));

        Assert.Equal(2, result.Total);
    }

    [Fact]
    public async Task Cancel_WhileSuspended_PersistsEndedEnrollments()
    {
        var (membership, _, _) = await MembershipWithEnrollments();
        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        await Memberships(r => r.Cancel(membership.Id, CancellationToken.None));

        Assert.Equal(
            [(EnrollmentStatus.Ended, (EnrollmentStatus?)null), (EnrollmentStatus.Ended, null)],
            await StoredEnrollments());
    }
}
