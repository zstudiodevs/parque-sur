using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Lectura de socios y entrenadores para otros módulos (Schedule).</summary>
public class MembersDirectoryTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    private Task<T> Directory<T>(Func<IMembersDirectory, Task<T>> action) => Fixture.Run(action);

    [Fact]
    public async Task GetCurrentCoachRole_OnlyCurrentAssignmentsOfActiveMembers()
    {
        var plan = await CreatePlan();
        var coachId = Guid.NewGuid();
        await CreateApproved(plan.Id, coachId);
        var current = Category();
        var scheduled = Category();
        await Coaches(r => r.Assign(coachId, current.SportId, current.CategoryId, CoachRole.Assistant, Today, CancellationToken.None));
        await Coaches(r => r.Assign(coachId, scheduled.SportId, scheduled.CategoryId, CoachRole.HeadCoach, Today.AddDays(5), CancellationToken.None));

        Assert.Equal(CoachRole.Assistant, await Directory(d => d.GetCurrentCoachRole(coachId, current.CategoryId, CancellationToken.None)));
        Assert.Null(await Directory(d => d.GetCurrentCoachRole(coachId, scheduled.CategoryId, CancellationToken.None)));
        Assert.Null(await Directory(d => d.GetCurrentCoachRole(Guid.NewGuid(), current.CategoryId, CancellationToken.None)));
        Assert.Equal([current.CategoryId], await Directory(d => d.GetCurrentCoachCategoryIds(coachId, CancellationToken.None)));
    }

    [Fact]
    public async Task GetCurrentCoachRole_SuspendedCoach_IsNull()
    {
        var plan = await CreatePlan();
        var coachId = Guid.NewGuid();
        var membership = await CreateApproved(plan.Id, coachId);
        var category = Category();
        await Coaches(r => r.Assign(coachId, category.SportId, category.CategoryId, CoachRole.HeadCoach, Today, CancellationToken.None));

        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        Assert.Null(await Directory(d => d.GetCurrentCoachRole(coachId, category.CategoryId, CancellationToken.None)));
    }

    [Fact]
    public async Task GetCurrentCommitteeSportIds_OnlyCurrentAssignmentsOfActiveMembers()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        var membership = await CreateApproved(plan.Id, userId);
        var hockey = Guid.NewGuid();
        await Committees(r => r.Assign(userId, hockey, Today, CancellationToken.None));
        await Committees(r => r.Assign(userId, Guid.NewGuid(), Today.AddDays(5), CancellationToken.None));

        Assert.Equal([hockey], await Directory(d => d.GetCurrentCommitteeSportIds(userId, CancellationToken.None)));
        Assert.Empty(await Directory(d => d.GetCurrentCommitteeSportIds(Guid.NewGuid(), CancellationToken.None)));

        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));
        Assert.Empty(await Directory(d => d.GetCurrentCommitteeSportIds(userId, CancellationToken.None)));
    }

    [Fact]
    public async Task GetActivePlayerMemberIds_OnlyActiveEnrollments()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var holderId = membership.Members[0].Id;
        var minorId = Minor(await AddMinor(membership.Id, "Lucía"), "Lucía").Id;
        var category = Category();
        await Enroll(membership.Id, holderId, category);
        await Enroll(membership.Id, minorId, category, byAdmin: false);

        Assert.Equal([holderId], await Directory(d => d.GetActivePlayerMemberIds(category.CategoryId, CancellationToken.None)));
    }

    [Fact]
    public async Task GetActiveCategories_OnlyActiveEnrollmentsOfThoseMembers()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var holderId = membership.Members[0].Id;
        var minorId = Minor(await AddMinor(membership.Id, "Lucía"), "Lucía").Id;
        var hockey = Category();
        var football = Category();
        await Enroll(membership.Id, holderId, hockey);
        await Enroll(membership.Id, minorId, football);
        await Enroll(membership.Id, minorId, Category(), byAdmin: false);

        var categories = await Directory(d => d.GetActiveCategories([holderId, minorId], CancellationToken.None));
        var onlyHolder = await Directory(d => d.GetActiveCategories([holderId], CancellationToken.None));

        Assert.Equal(2, categories.Count);
        Assert.Contains(new MemberCategoryDto(minorId, football.CategoryId), categories);
        Assert.Equal([new MemberCategoryDto(holderId, hockey.CategoryId)], onlyHolder);
        Assert.Empty(await Directory(d => d.GetActiveCategories([], CancellationToken.None)));
    }

    [Fact]
    public async Task GetManagedMemberIds_HolderManagesTheGroup_OthersOnlyThemselves()
    {
        var plan = await CreatePlan();
        var holderUserId = Guid.NewGuid();
        var partnerUserId = Guid.NewGuid();
        var membership = await CreateApproved(plan.Id, holderUserId);
        await AddAccountMember(membership.Id, partnerUserId, byAdmin: true);
        var withMinor = await AddMinor(membership.Id, "Lucía");
        var removedId = Minor(await AddMinor(membership.Id, "Tomás"), "Tomás").Id;
        await Memberships(r => r.RemoveMember(membership.Id, removedId, CancellationToken.None));
        var holderId = Member(withMinor, holderUserId).Id;
        var partnerId = Member(withMinor, partnerUserId).Id;
        var luciaId = Minor(withMinor, "Lucía").Id;

        var byHolder = await Directory(d => d.GetManagedMemberIds(holderUserId, CancellationToken.None));
        var byPartner = await Directory(d => d.GetManagedMemberIds(partnerUserId, CancellationToken.None));

        Assert.Equal(new[] { holderId, partnerId, luciaId }.Order(), byHolder.Order());
        Assert.Equal([partnerId], byPartner);
        Assert.Empty(await Directory(d => d.GetManagedMemberIds(Guid.NewGuid(), CancellationToken.None)));
    }

    [Fact]
    public async Task GetMembers_WithHolderAndMinorData()
    {
        var plan = await CreatePlan();
        var holderUserId = Guid.NewGuid();
        var membership = await AddMinor((await CreateApproved(plan.Id, holderUserId)).Id, "Lucía", birthDate: Today.AddYears(-9));
        var holder = Member(membership, holderUserId);
        var lucia = Minor(membership, "Lucía");

        var members = (await Directory(d => d.GetMembers([holder.Id, lucia.Id, Guid.NewGuid()], CancellationToken.None)))
            .ToDictionary(m => m.MemberId);

        Assert.Equal(2, members.Count);
        Assert.Equal(new MemberInfoDto(holder.Id, holderUserId, holderUserId, null, null, null, null), members[holder.Id]);
        Assert.Equal(
            new MemberInfoDto(lucia.Id, null, holderUserId, "Lucía", "Pérez", Today.AddYears(-9), Gender.Female),
            members[lucia.Id]);
    }
}
