using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Inscripciones a deportes: escrituras sobre el agregado, listado y conteos.</summary>
public class EnrollmentsRepositoryTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    private async Task<(MembershipDto Membership, Guid HolderId)> ActiveMembership()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        return (membership, membership.Members[0].Id);
    }

    // --- Escrituras ------------------------------------------------------------------------------

    [Fact]
    public async Task Enroll_ByMember_PersistsPending()
    {
        var (membership, holderId) = await ActiveMembership();
        var category = Category();

        await Enroll(membership.Id, holderId, category, byAdmin: false);

        var enrollment = LastEnrollment(await Get(membership.Id), holderId);
        Assert.Equal(
            (category.SportId, category.CategoryId, EnrollmentStatus.Pending, holderId),
            (enrollment.SportId, enrollment.CategoryId, enrollment.Status, enrollment.MemberId));
        Assert.Null(enrollment.ReviewedAt);
    }

    [Fact]
    public async Task Enroll_ByAdmin_PersistsActive()
    {
        var (membership, holderId) = await ActiveMembership();

        await Enroll(membership.Id, holderId, byAdmin: true);

        var enrollment = LastEnrollment(await Get(membership.Id), holderId);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.NotNull(enrollment.ReviewedAt);
    }

    [Fact]
    public async Task Enroll_DomainRuleViolated_ThrowsAndSavesNothing()
    {
        var (membership, holderId) = await ActiveMembership();

        await Assert.ThrowsAsync<CategoryNotAvailableException>(() => Enroll(membership.Id, holderId, Category(isAvailable: false)));

        Assert.Empty((await Get(membership.Id)).Members[0].Enrollments);
    }

    [Fact]
    public async Task Enroll_SameSportTwice_Throws()
    {
        var (membership, holderId) = await ActiveMembership();
        var sportId = Guid.NewGuid();
        await Enroll(membership.Id, holderId, Category(sportId));

        await Assert.ThrowsAsync<EnrollmentAlreadyExistsException>(() => Enroll(membership.Id, holderId, Category(sportId)));
    }

    [Fact]
    public async Task Enroll_UnknownMember_Throws()
    {
        var (membership, _) = await ActiveMembership();

        await Assert.ThrowsAsync<MemberNotFoundException>(() => Enroll(membership.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task ApproveEnrollment_Persists()
    {
        var (membership, holderId) = await ActiveMembership();
        var enrollment = LastEnrollment(await Enroll(membership.Id, holderId, byAdmin: false), holderId);

        await Memberships(r => r.ApproveEnrollment(membership.Id, enrollment.Id, AdminId, CancellationToken.None));

        Assert.Equal(EnrollmentStatus.Active, LastEnrollment(await Get(membership.Id), holderId).Status);
    }

    [Fact]
    public async Task RejectEnrollment_PersistsReason()
    {
        var (membership, holderId) = await ActiveMembership();
        var enrollment = LastEnrollment(await Enroll(membership.Id, holderId, byAdmin: false), holderId);

        await Memberships(r => r.RejectEnrollment(membership.Id, enrollment.Id, AdminId, " Cupo completo ", CancellationToken.None));

        var read = LastEnrollment(await Get(membership.Id), holderId);
        Assert.Equal((EnrollmentStatus.Rejected, "Cupo completo"), (read.Status, read.RejectionReason));
    }

    [Fact]
    public async Task EndEnrollment_PersistsAndAllowsReenrolling()
    {
        var (membership, holderId) = await ActiveMembership();
        var sportId = Guid.NewGuid();
        var enrollment = LastEnrollment(await Enroll(membership.Id, holderId, Category(sportId)), holderId);

        await Memberships(r => r.EndEnrollment(membership.Id, enrollment.Id, CancellationToken.None));
        await Enroll(membership.Id, holderId, Category(sportId));

        var enrollments = (await Get(membership.Id)).Members[0].Enrollments;
        Assert.Equal([EnrollmentStatus.Active, EnrollmentStatus.Ended], enrollments.Select(e => e.Status));
        Assert.NotNull(enrollments[1].EndedAt);
    }

    [Fact]
    public async Task ChangeEnrollmentCategory_PersistsKeepingTheEnrollment()
    {
        var (membership, holderId) = await ActiveMembership();
        var sportId = Guid.NewGuid();
        var enrollment = LastEnrollment(await Enroll(membership.Id, holderId, Category(sportId)), holderId);
        var newCategory = Category(sportId);

        await Memberships(r => r.ChangeEnrollmentCategory(
            membership.Id, enrollment.Id, newCategory, Gender.Female, sportAge: 14, CancellationToken.None));

        var read = LastEnrollment(await Get(membership.Id), holderId);
        Assert.Equal((enrollment.Id, newCategory.CategoryId, EnrollmentStatus.Active), (read.Id, read.CategoryId, read.Status));
    }

    [Fact]
    public async Task BonifyEnrollment_PersistsAndSurvivesCategoryChange()
    {
        var (membership, holderId) = await ActiveMembership();
        var sportId = Guid.NewGuid();
        var enrollment = LastEnrollment(await Enroll(membership.Id, holderId, Category(sportId)), holderId);

        var bonified = await Memberships(r => r.BonifyEnrollment(membership.Id, enrollment.Id, AdminId, CancellationToken.None));
        await Memberships(r => r.ChangeEnrollmentCategory(
            membership.Id, enrollment.Id, Category(sportId), Gender.Female, sportAge: 14, CancellationToken.None));

        Assert.True(LastEnrollment(bonified, holderId).IsBonified);
        Assert.True(LastEnrollment(await Get(membership.Id), holderId).IsBonified);
        var stored = await Db(db => db.Enrollments.SingleAsync(e => e.Id == enrollment.Id));
        Assert.Equal(AdminId, stored.BonifiedByUserId);
        Assert.NotNull(stored.BonifiedAt);
    }

    [Fact]
    public async Task RemoveEnrollmentBonification_Persists()
    {
        var (membership, holderId) = await ActiveMembership();
        var enrollment = LastEnrollment(await Enroll(membership.Id, holderId), holderId);
        await Memberships(r => r.BonifyEnrollment(membership.Id, enrollment.Id, AdminId, CancellationToken.None));

        await Memberships(r => r.RemoveEnrollmentBonification(membership.Id, enrollment.Id, CancellationToken.None));

        Assert.False(LastEnrollment(await Get(membership.Id), holderId).IsBonified);
        var stored = await Db(db => db.Enrollments.SingleAsync(e => e.Id == enrollment.Id));
        Assert.Null(stored.BonifiedAt);
    }

    [Fact]
    public async Task BonifyEnrollment_Twice_Throws()
    {
        var (membership, holderId) = await ActiveMembership();
        var enrollment = LastEnrollment(await Enroll(membership.Id, holderId), holderId);
        await Memberships(r => r.BonifyEnrollment(membership.Id, enrollment.Id, AdminId, CancellationToken.None));

        await Assert.ThrowsAsync<EnrollmentAlreadyBonifiedException>(() =>
            Memberships(r => r.BonifyEnrollment(membership.Id, enrollment.Id, AdminId, CancellationToken.None)));
    }

    [Fact]
    public async Task ChangeEnrollmentCategory_OtherSport_Throws()
    {
        var (membership, holderId) = await ActiveMembership();
        var enrollment = LastEnrollment(await Enroll(membership.Id, holderId), holderId);

        await Assert.ThrowsAsync<CategorySportMismatchException>(() => Memberships(r => r.ChangeEnrollmentCategory(
            membership.Id, enrollment.Id, Category(), Gender.Female, sportAge: 14, CancellationToken.None)));
    }

    [Fact]
    public async Task EnrollmentChange_UnknownEnrollment_Throws()
    {
        var (membership, _) = await ActiveMembership();

        await Assert.ThrowsAsync<EnrollmentNotFoundException>(() =>
            Memberships(r => r.ApproveEnrollment(membership.Id, Guid.NewGuid(), AdminId, CancellationToken.None)));
        await Assert.ThrowsAsync<EnrollmentNotFoundException>(() =>
            Memberships(r => r.EndEnrollment(membership.Id, Guid.NewGuid(), CancellationToken.None)));
    }

    // --- Listado ---------------------------------------------------------------------------------

    /// <summary>
    /// Titular con cuenta: fútbol activo y hockey pendiente. Menor "Lucía Pérez": hockey activo. Otra afiliación:
    /// hockey rechazado. Pedidas en ese orden.
    /// </summary>
    private async Task<(Guid Hockey, Guid Football, MembershipDto Membership, Guid HolderId, Guid MinorId)> EnrollmentsDataset()
    {
        var hockey = Guid.NewGuid();
        var football = Guid.NewGuid();
        var (membership, holderId) = await ActiveMembership();
        var minorId = Minor(await AddMinor(membership.Id, "Lucía", "Pérez"), "Lucía").Id;
        await Enroll(membership.Id, holderId, Category(football));
        await Enroll(membership.Id, holderId, Category(hockey), byAdmin: false);
        await Enroll(membership.Id, minorId, Category(hockey));
        var other = await CreateApproved(membership.Plan.Id);
        var rejected = LastEnrollment(await Enroll(other.Id, other.Members[0].Id, Category(hockey), byAdmin: false), other.Members[0].Id);
        await Memberships(r => r.RejectEnrollment(other.Id, rejected.Id, AdminId, "No", CancellationToken.None));
        return (hockey, football, membership, holderId, minorId);
    }

    [Fact]
    public async Task SearchEnrollments_NewestFirstWithMemberData()
    {
        var (hockey, _, membership, holderId, minorId) = await EnrollmentsDataset();
        var holder = await Get(membership.Id);

        var result = await Memberships(r => r.SearchEnrollments(null, null, 1, 20, CancellationToken.None));

        Assert.Equal(4, result.Total);
        var minorEnrollment = result.Items[1];
        Assert.Equal(
            (membership.Id, minorId, (Guid?)null, "Lucía Pérez", hockey, EnrollmentStatus.Active),
            (minorEnrollment.MembershipId, minorEnrollment.MemberId, minorEnrollment.UserId, minorEnrollment.MemberName,
                minorEnrollment.SportId, minorEnrollment.Status));
        var holderEnrollment = result.Items[2];
        Assert.Equal(
            (holderId, holder.Members[0].UserId, holder.Members[0].MemberNumber, string.Empty),
            (holderEnrollment.MemberId, holderEnrollment.UserId, holderEnrollment.MemberNumber, holderEnrollment.MemberName));
        Assert.Equal(result.Items.OrderByDescending(e => e.RequestedAt), result.Items);
    }

    [Fact]
    public async Task ExportEnrollments_SameRowsAsTheListWithoutPaging()
    {
        var (hockey, _, _, _, _) = await EnrollmentsDataset();

        var list = await Memberships(r => r.SearchEnrollments(null, null, 1, 20, CancellationToken.None));
        var exported = await Memberships(r => r.ExportEnrollments(null, null, 10_000, CancellationToken.None));

        Assert.Equal(list.Items, exported);
        Assert.Equal(2, (await Memberships(r => r.ExportEnrollments(null, null, 2, CancellationToken.None))).Count);
        Assert.All(
            await Memberships(r => r.ExportEnrollments(EnrollmentStatus.Active, hockey, 10_000, CancellationToken.None)),
            e => Assert.Equal((hockey, EnrollmentStatus.Active), (e.SportId, e.Status)));
    }

    [Fact]
    public async Task SearchEnrollments_FiltersByStatusAndSport()
    {
        var (hockey, football, _, _, _) = await EnrollmentsDataset();

        var pending = await Memberships(r => r.SearchEnrollments(EnrollmentStatus.Pending, null, 1, 20, CancellationToken.None));
        var hockeyEnrollments = await Memberships(r => r.SearchEnrollments(null, hockey, 1, 20, CancellationToken.None));
        var activeFootball = await Memberships(r => r.SearchEnrollments(EnrollmentStatus.Active, football, 1, 20, CancellationToken.None));

        Assert.Equal((1, hockey), (pending.Total, Assert.Single(pending.Items).SportId));
        Assert.Equal(3, hockeyEnrollments.Total);
        Assert.Equal(1, activeFootball.Total);
    }

    [Theory]
    [InlineData(1, 3, 1, 3, 3)]
    [InlineData(2, 3, 2, 3, 1)]
    [InlineData(0, 0, 1, 1, 1)]
    [InlineData(-5, 500, 1, 100, 4)]
    public async Task SearchEnrollments_PagesAndClampsArguments(int page, int pageSize, int expectedPage, int expectedPageSize, int expectedItems)
    {
        await EnrollmentsDataset();

        var result = await Memberships(r => r.SearchEnrollments(null, null, page, pageSize, CancellationToken.None));

        Assert.Equal((4, expectedPage, expectedPageSize, expectedItems), (result.Total, result.Page, result.PageSize, result.Items.Count));
    }

    // --- Conteos ---------------------------------------------------------------------------------

    [Fact]
    public async Task GetEnrollmentCounts_CountsLivingByCategory()
    {
        var hockey = Guid.NewGuid();
        var sub14 = Guid.NewGuid();
        var sub16 = Guid.NewGuid();
        var (membership, holderId) = await ActiveMembership();
        var minorId = Minor(await AddMinor(membership.Id, "Lucía"), "Lucía").Id;
        var ended = LastEnrollment(await Enroll(membership.Id, holderId, Category(hockey, sub16)), holderId);
        await Memberships(r => r.EndEnrollment(membership.Id, ended.Id, CancellationToken.None));
        await Enroll(membership.Id, holderId, Category(hockey, sub16), byAdmin: false);
        await Enroll(membership.Id, minorId, Category(hockey, sub14));
        await Enroll(membership.Id, minorId, Category());

        var counts = await Memberships(r => r.GetEnrollmentCounts(hockey, CancellationToken.None));

        Assert.Equal(
            [new CategoryEnrollmentCountDto(sub14, 1, 0), new CategoryEnrollmentCountDto(sub16, 0, 1)],
            counts.OrderBy(c => c.ActiveCount == 0));
    }

    [Fact]
    public async Task GetAllEnrollmentCounts_IncludesEverySport()
    {
        var (membership, holderId) = await ActiveMembership();
        var hockey = Category();
        var football = Category();
        await Enroll(membership.Id, holderId, hockey);
        await Enroll(membership.Id, holderId, football, byAdmin: false);

        var counts = await Memberships(r => r.GetAllEnrollmentCounts(CancellationToken.None));

        Assert.Equal(2, counts.Count);
        Assert.Contains(new SportCategoryEnrollmentCountDto(hockey.SportId, hockey.CategoryId, 1, 0), counts);
        Assert.Contains(new SportCategoryEnrollmentCountDto(football.SportId, football.CategoryId, 0, 1), counts);
    }

    [Fact]
    public async Task GetEnrollmentCounts_NoEnrollments_ReturnsEmpty() =>
        Assert.Empty(await Memberships(r => r.GetEnrollmentCounts(Guid.NewGuid(), CancellationToken.None)));
}
