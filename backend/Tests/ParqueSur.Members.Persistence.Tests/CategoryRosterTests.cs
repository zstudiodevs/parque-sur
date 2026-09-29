using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Plantel de una categoría: las inscripciones vivas con su miembro y el titular de la afiliación.</summary>
public class CategoryRosterTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    private Task<IReadOnlyList<CategoryRosterEntryDto>> Roster(Guid categoryId) =>
        Memberships(r => r.GetCategoryRoster(categoryId, CancellationToken.None));

    [Fact]
    public async Task GetCategoryRoster_ReturnsActiveAndPendingWithTheirHolder()
    {
        var plan = await CreatePlan();
        var holderUserId = Guid.NewGuid();
        var membership = await CreateApproved(plan.Id, holderUserId);
        var holder = membership.Members[0];
        var minor = Minor(await AddMinor(membership.Id, "Lucía", birthDate: Today.AddYears(-12)), "Lucía");
        var category = Category();
        await Enroll(membership.Id, holder.Id, category);
        await Enroll(membership.Id, minor.Id, category, byAdmin: false);

        var roster = await Roster(category.CategoryId);

        Assert.Equal(2, roster.Count);
        var holderEntry = roster.Single(e => e.MemberId == holder.Id);
        Assert.Equal(
            (EnrollmentStatus.Active, (Guid?)holderUserId, true, (Guid?)holderUserId),
            (holderEntry.Status, holderEntry.UserId, holderEntry.IsHolder, holderEntry.HolderUserId));
        var minorEntry = roster.Single(e => e.MemberId == minor.Id);
        Assert.Equal(
            (EnrollmentStatus.Pending, (Guid?)null, false, "Lucía", "Pérez", (DateOnly?)Today.AddYears(-12), (Gender?)Gender.Female, (Guid?)holderUserId),
            (minorEntry.Status, minorEntry.UserId, minorEntry.IsHolder, minorEntry.FirstName, minorEntry.LastName, minorEntry.BirthDate,
                minorEntry.Gender, minorEntry.HolderUserId));
        Assert.Equal(minor.MemberNumber, minorEntry.MemberNumber);
    }

    [Fact]
    public async Task GetCategoryRoster_ExcludesOtherCategoriesAndEndedOrRejected()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var holderId = membership.Members[0].Id;
        var minorId = Minor(await AddMinor(membership.Id, "Lucía"), "Lucía").Id;
        var category = Category();
        await Enroll(membership.Id, holderId, category);
        await Enroll(membership.Id, minorId, Category());
        var ended = LastEnrollment(await Get(membership.Id), holderId);
        await Memberships(r => r.EndEnrollment(membership.Id, ended.Id, CancellationToken.None));
        var rejected = LastEnrollment(await Enroll(membership.Id, minorId, category, byAdmin: false), minorId);
        await Memberships(r => r.RejectEnrollment(membership.Id, rejected.Id, AdminId, "Cupo completo", CancellationToken.None));

        Assert.Empty(await Roster(category.CategoryId));
    }

    [Fact]
    public async Task GetCategoryRoster_ExcludesSuspendedMemberships()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var category = Category();
        await Enroll(membership.Id, membership.Members[0].Id, category);

        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        // Mismo criterio que los conteos del entrenador: las suspendidas no cuentan
        Assert.Empty(await Roster(category.CategoryId));
    }
}
