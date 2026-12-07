using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;

namespace ParqueSur.Members.Persistence.Tests;

public class CommitteesRepositoryTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    private static readonly Guid Hockey = Guid.NewGuid();
    private static readonly Guid Football = Guid.NewGuid();

    private PlanDto? plan;

    /// <summary>Socio activo de una afiliación activa: puede integrar una subcomisión.</summary>
    private async Task<(Guid UserId, MembershipDto Membership)> ActiveMember()
    {
        plan ??= await CreatePlan();
        var userId = Guid.NewGuid();
        return (userId, await CreateApproved(plan.Id, userId));
    }

    private Task<CommitteeAssignmentDataDto> Assign(Guid userId, Guid? sportId = null, DateOnly? from = null) =>
        Committees(r => r.Assign(userId, sportId ?? Hockey, from ?? Today, CancellationToken.None));

    private Task<CommitteeAssignmentDataDto> End(Guid assignmentId) =>
        Committees(r => r.End(assignmentId, CancellationToken.None));

    private Task<IReadOnlyList<CommitteeAssignmentDataDto>> Current(Guid userId) =>
        Committees(r => r.GetCurrentAssignmentsOfUser(userId, CancellationToken.None));

    // --- Asignar ---------------------------------------------------------------------------------

    [Fact]
    public async Task Assign_ActiveMember_Persists()
    {
        var (userId, membership) = await ActiveMember();

        var assignment = await Assign(userId, from: Today.AddDays(-3));

        Assert.Equal(
            new CommitteeAssignmentDataDto(assignment.Id, membership.Members[0].Id, userId, Hockey, Today.AddDays(-3), null),
            assignment);
        Assert.Equal([assignment], await Committees(r => r.GetAssignments(null, includeEnded: false, CancellationToken.None)));
    }

    [Fact]
    public async Task Assign_UserWithoutMembership_Throws() =>
        await Assert.ThrowsAsync<CommitteeNotActiveMemberException>(() => Assign(Guid.NewGuid()));

    [Fact]
    public async Task Assign_MemberOfSuspendedMembership_Throws()
    {
        var (userId, membership) = await ActiveMember();
        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        await Assert.ThrowsAsync<CommitteeNotActiveMemberException>(() => Assign(userId));
    }

    [Fact]
    public async Task Assign_SameSportTwice_Throws()
    {
        var (userId, _) = await ActiveMember();
        await Assign(userId);

        await Assert.ThrowsAsync<CommitteeAlreadyAssignedException>(() => Assign(userId, from: Today.AddDays(10)));
    }

    [Fact]
    public async Task Assign_SameSportAfterEnding_Succeeds()
    {
        var (userId, _) = await ActiveMember();
        var first = await Assign(userId, from: Today.AddDays(-30));
        await End(first.Id);

        var second = await Assign(userId);

        Assert.NotEqual(first.Id, second.Id);
    }

    // --- Consultas -------------------------------------------------------------------------------

    [Fact]
    public async Task GetAssignments_FiltersBySportAndEnded()
    {
        var (userId, _) = await ActiveMember();
        var (otherUserId, _) = await ActiveMember();
        var current = await Assign(userId);
        var scheduled = await Assign(otherUserId, from: Today.AddDays(7));
        var football = await Assign(userId, Football);
        var (endedUserId, _) = await ActiveMember();
        var ended = await Assign(endedUserId, from: Today.AddDays(-30));
        await End(ended.Id);

        var hockey = await Committees(r => r.GetAssignments(Hockey, includeEnded: false, CancellationToken.None));
        var hockeyWithEnded = await Committees(r => r.GetAssignments(Hockey, includeEnded: true, CancellationToken.None));
        var all = await Committees(r => r.GetAssignments(null, includeEnded: false, CancellationToken.None));

        Assert.Equal(new[] { current.Id, scheduled.Id }.Order(), hockey.Select(a => a.Id).Order());
        Assert.Equal(new[] { current.Id, scheduled.Id, ended.Id }.Order(), hockeyWithEnded.Select(a => a.Id).Order());
        Assert.Equal(new[] { current.Id, scheduled.Id, football.Id }.Order(), all.Select(a => a.Id).Order());
    }

    [Fact]
    public async Task GetCurrentAssignmentsOfUser_OnlyCurrentOnes()
    {
        var (userId, _) = await ActiveMember();
        var current = await Assign(userId);
        await Assign(userId, Football, Today.AddDays(1));

        Assert.Equal([current], await Current(userId));
        Assert.Empty(await Current(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetCurrentAssignmentsOfUser_NotCountingWhileMembershipIsSuspended()
    {
        var (userId, membership) = await ActiveMember();
        await Assign(userId);

        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));
        Assert.Empty(await Current(userId));

        await Memberships(r => r.Reactivate(membership.Id, CancellationToken.None));
        Assert.Single(await Current(userId));
    }

    // --- Terminar --------------------------------------------------------------------------------

    [Fact]
    public async Task End_Started_KeepsHistoryUntilYesterday()
    {
        var (userId, _) = await ActiveMember();
        var assignment = await Assign(userId, from: Today.AddDays(-10));

        var ended = await End(assignment.Id);

        Assert.Equal((userId, Today.AddDays(-1)), (ended.UserId, ended.To));
        var stored = await Db(db => db.SportCommitteeAssignments.AsNoTracking().SingleAsync(c => c.Id == assignment.Id));
        Assert.Equal(Today.AddDays(-1), stored.To);
        Assert.Empty(await Current(userId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task End_NotStartedBeforeToday_IsDeleted(int daysFromToday)
    {
        var (userId, _) = await ActiveMember();
        var assignment = await Assign(userId, from: Today.AddDays(daysFromToday));

        await End(assignment.Id);

        Assert.Equal(0, await Db(db => db.SportCommitteeAssignments.CountAsync()));
    }

    [Fact]
    public async Task End_AlreadyEnded_Throws()
    {
        var (userId, _) = await ActiveMember();
        var assignment = await Assign(userId, from: Today.AddDays(-10));
        await End(assignment.Id);

        await Assert.ThrowsAsync<CommitteeAssignmentNotEndableException>(() => End(assignment.Id));
    }

    [Fact]
    public async Task End_Unknown_Throws() =>
        await Assert.ThrowsAsync<CommitteeAssignmentNotFoundException>(() => End(Guid.NewGuid()));
}
