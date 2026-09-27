using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;

namespace ParqueSur.Members.Persistence.Tests;

public class CoachesRepositoryTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    private static readonly Guid Hockey = Guid.NewGuid();
    private static readonly Guid Football = Guid.NewGuid();

    private PlanDto? plan;

    /// <summary>Socio activo de una afiliación activa: puede entrenar.</summary>
    private async Task<(Guid UserId, MembershipDto Membership)> ActiveMember()
    {
        plan ??= await CreatePlan();
        var userId = Guid.NewGuid();
        return (userId, await CreateApproved(plan.Id, userId));
    }

    private Task<CoachAssignmentDataDto> Assign(
        Guid userId, Guid? categoryId = null, DateOnly? from = null, Guid? sportId = null, CoachRole role = CoachRole.HeadCoach) =>
        Coaches(r => r.Assign(userId, sportId ?? Hockey, categoryId ?? Guid.NewGuid(), role, from ?? Today, CancellationToken.None));

    private Task<IReadOnlyList<CoachAssignmentDataDto>> Current(Guid userId) =>
        Coaches(r => r.GetCurrentAssignmentsOfUser(userId, CancellationToken.None));

    // --- Asignar ---------------------------------------------------------------------------------

    [Fact]
    public async Task Assign_ActiveMember_Persists()
    {
        var (userId, membership) = await ActiveMember();
        var categoryId = Guid.NewGuid();

        var assignment = await Assign(userId, categoryId, Today.AddDays(-3), role: CoachRole.Assistant);

        Assert.Equal(
            new CoachAssignmentDataDto(assignment.Id, membership.Members[0].Id, userId, Hockey, categoryId, CoachRole.Assistant, Today.AddDays(-3), null),
            assignment);
        Assert.Equal([assignment], await Coaches(r => r.GetAssignments(null, includeEnded: false, CancellationToken.None)));
    }

    [Fact]
    public async Task Assign_UserWithoutMembership_Throws() =>
        await Assert.ThrowsAsync<CoachNotActiveMemberException>(() => Assign(Guid.NewGuid()));

    [Fact]
    public async Task Assign_HolderOfPendingMembership_Throws()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        await Request(plan.Id, userId);

        await Assert.ThrowsAsync<CoachNotActiveMemberException>(() => Assign(userId));
    }

    [Fact]
    public async Task Assign_PendingMemberOfActiveMembership_Throws()
    {
        var (_, membership) = await ActiveMember();
        var userId = Guid.NewGuid();
        await AddAccountMember(membership.Id, userId, byAdmin: false);

        await Assert.ThrowsAsync<CoachNotActiveMemberException>(() => Assign(userId));
    }

    [Fact]
    public async Task Assign_MemberOfSuspendedMembership_Throws()
    {
        var (userId, membership) = await ActiveMember();
        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        await Assert.ThrowsAsync<CoachNotActiveMemberException>(() => Assign(userId));
    }

    [Fact]
    public async Task Assign_SameCategoryTwice_Throws()
    {
        var (userId, _) = await ActiveMember();
        var categoryId = Guid.NewGuid();
        await Assign(userId, categoryId);

        await Assert.ThrowsAsync<CoachAlreadyAssignedException>(() => Assign(userId, categoryId, Today.AddDays(10), role: CoachRole.Assistant));
    }

    [Fact]
    public async Task Assign_SameCategoryAfterEnding_Succeeds()
    {
        var (userId, _) = await ActiveMember();
        var categoryId = Guid.NewGuid();
        var first = await Assign(userId, categoryId, Today.AddDays(-30));
        await Coaches(r => r.End(first.Id, CancellationToken.None));

        var second = await Assign(userId, categoryId);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public async Task Assign_InvalidRole_ThrowsDomainException()
    {
        var (userId, _) = await ActiveMember();

        await Assert.ThrowsAsync<CoachRoleInvalidException>(() => Assign(userId, role: (CoachRole)99));
    }

    // --- Consultas -------------------------------------------------------------------------------

    [Fact]
    public async Task GetAssignments_FiltersBySportAndEnded()
    {
        var (userId, _) = await ActiveMember();
        var current = await Assign(userId, sportId: Hockey);
        var scheduled = await Assign(userId, sportId: Hockey, from: Today.AddDays(7));
        var football = await Assign(userId, sportId: Football);
        var ended = await Assign(userId, sportId: Hockey, from: Today.AddDays(-30));
        await Coaches(r => r.End(ended.Id, CancellationToken.None));

        var hockey = await Coaches(r => r.GetAssignments(Hockey, includeEnded: false, CancellationToken.None));
        var hockeyWithEnded = await Coaches(r => r.GetAssignments(Hockey, includeEnded: true, CancellationToken.None));
        var all = await Coaches(r => r.GetAssignments(null, includeEnded: false, CancellationToken.None));

        Assert.Equal(new[] { current.Id, scheduled.Id }.Order(), hockey.Select(a => a.Id).Order());
        Assert.Equal(new[] { current.Id, scheduled.Id, ended.Id }.Order(), hockeyWithEnded.Select(a => a.Id).Order());
        Assert.Equal(new[] { current.Id, scheduled.Id, football.Id }.Order(), all.Select(a => a.Id).Order());
        Assert.Equal(Today.AddDays(-1), hockeyWithEnded.Single(a => a.Id == ended.Id).To);
    }

    [Fact]
    public async Task GetCurrentAssignmentsOfUser_OnlyCurrentOnes()
    {
        var (userId, _) = await ActiveMember();
        var (otherUserId, _) = await ActiveMember();
        var current = await Assign(userId, from: Today);
        await Assign(userId, from: Today.AddDays(1));
        var ended = await Assign(userId, from: Today.AddDays(-30));
        await Coaches(r => r.End(ended.Id, CancellationToken.None));
        await Assign(otherUserId);

        Assert.Equal([current], await Current(userId));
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

    [Fact]
    public async Task GetCurrentAssignmentsOfUser_NotACoach_ReturnsEmpty() =>
        Assert.Empty(await Current(Guid.NewGuid()));

    // --- Terminar --------------------------------------------------------------------------------

    [Fact]
    public async Task End_Started_KeepsHistoryUntilYesterday()
    {
        var (userId, _) = await ActiveMember();
        var assignment = await Assign(userId, from: Today.AddDays(-10));

        await Coaches(r => r.End(assignment.Id, CancellationToken.None));

        var stored = await Db(db => db.CoachAssignments.AsNoTracking().SingleAsync(c => c.Id == assignment.Id));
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

        await Coaches(r => r.End(assignment.Id, CancellationToken.None));

        Assert.Equal(0, await Db(db => db.CoachAssignments.CountAsync()));
    }

    [Fact]
    public async Task End_AlreadyEnded_Throws()
    {
        var (userId, _) = await ActiveMember();
        var assignment = await Assign(userId, from: Today.AddDays(-10));
        await Coaches(r => r.End(assignment.Id, CancellationToken.None));

        await Assert.ThrowsAsync<CoachAssignmentNotEndableException>(() => Coaches(r => r.End(assignment.Id, CancellationToken.None)));
    }

    [Fact]
    public async Task End_Unknown_Throws() =>
        await Assert.ThrowsAsync<CoachAssignmentNotFoundException>(() => Coaches(r => r.End(Guid.NewGuid(), CancellationToken.None)));
}
