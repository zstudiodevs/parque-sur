namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Las afiliaciones que pagan la cuota del mes (para Billing).</summary>
public class ActiveMembershipIdsTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    [Fact]
    public async Task GetActiveMembershipIds_OnlyActive_OldestFirst()
    {
        var plan = await CreatePlan();
        var first = await CreateApproved(plan.Id);
        var second = await Approve((await Request(plan.Id)).Id);
        await Request(plan.Id);
        var suspended = await CreateApproved(plan.Id);
        await Memberships(r => r.Suspend(suspended.Id, CancellationToken.None));
        var cancelled = await CreateApproved(plan.Id);
        await Memberships(r => r.Cancel(cancelled.Id, CancellationToken.None));

        var ids = await Memberships(r => r.GetActiveMembershipIds(CancellationToken.None));

        Assert.Equal([first.Id, second.Id], ids);
    }
}
