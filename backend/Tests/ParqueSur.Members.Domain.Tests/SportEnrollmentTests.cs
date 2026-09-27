using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

public class SportEnrollmentTests
{
    // --- Alta ------------------------------------------------------------------------------------

    [Fact]
    public void Enroll_ByMember_IsPending()
    {
        var membership = Active();
        var category = Category();

        var enrollment = Enroll(membership, membership.Holder, category, byAdmin: false);

        Assert.Equal(EnrollmentStatus.Pending, enrollment.Status);
        Assert.Equal(category.SportId, enrollment.SportId);
        Assert.Equal(category.CategoryId, enrollment.CategoryId);
        Assert.Equal(membership.Holder.Id, enrollment.MemberId);
        Assert.Equal(membership.Holder.UserId, enrollment.RequestedByUserId);
        Assert.Null(enrollment.ReviewedAt);
        Assert.Contains(enrollment, membership.Holder.Enrollments);
    }

    [Fact]
    public void Enroll_ByAdmin_IsActive()
    {
        var membership = Active();

        var enrollment = Enroll(membership, membership.Holder, byAdmin: true);

        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Equal(AdminId, enrollment.ReviewedByUserId);
        Assert.NotNull(enrollment.ReviewedAt);
    }

    [Theory]
    [InlineData(MembershipStatus.Pending)]
    [InlineData(MembershipStatus.Suspended)]
    [InlineData(MembershipStatus.Cancelled)]
    public void Enroll_MembershipNotActive_Throws(MembershipStatus status)
    {
        var membership = InStatus(status);

        Assert.Throws<MembershipInvalidStatusException>(() => Enroll(membership, membership.Holder));
    }

    [Fact]
    public void Enroll_PendingMember_Throws()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: false, Now);

        Assert.Throws<MemberInvalidStatusException>(() => Enroll(membership, member));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Enroll_SameSportWhileLiving_Throws(bool firstByAdmin)
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        Enroll(membership, membership.Holder, Category(sportId), byAdmin: firstByAdmin);

        Assert.Throws<EnrollmentAlreadyExistsException>(() => Enroll(membership, membership.Holder, Category(sportId)));
    }

    [Fact]
    public void Enroll_SameSportAfterEnding_Succeeds()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        membership.EndEnrollment(Enroll(membership, membership.Holder, Category(sportId)), Now);

        var enrollment = Enroll(membership, membership.Holder, Category(sportId));

        Assert.Equal(2, membership.Holder.Enrollments.Count);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }

    [Fact]
    public void Enroll_OtherSport_Succeeds()
    {
        var membership = Active();
        Enroll(membership, membership.Holder);

        Enroll(membership, membership.Holder);

        Assert.Equal(2, membership.Holder.Enrollments.Count);
    }

    [Fact]
    public void Enroll_SameSportForAnotherMember_Succeeds()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);
        var sportId = Guid.NewGuid();
        Enroll(membership, membership.Holder, Category(sportId));

        var enrollment = Enroll(membership, member, Category(sportId));

        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }

    [Fact]
    public void Enroll_CategoryNotAvailable_Throws()
    {
        var membership = Active();

        Assert.Throws<CategoryNotAvailableException>(() => Enroll(membership, membership.Holder, Category(isAvailable: false)));
    }

    [Theory]
    [InlineData(CategoryGender.Male, Gender.Male)]
    [InlineData(CategoryGender.Female, Gender.Female)]
    [InlineData(CategoryGender.Mixed, Gender.Male)]
    [InlineData(CategoryGender.Mixed, Gender.Female)]
    public void Enroll_GenderFits_Succeeds(CategoryGender categoryGender, Gender gender)
    {
        var membership = Active();

        var enrollment = Enroll(membership, membership.Holder, Category(gender: categoryGender), gender: gender);

        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }

    [Theory]
    [InlineData(CategoryGender.Male, Gender.Female)]
    [InlineData(CategoryGender.Female, Gender.Male)]
    public void Enroll_GenderMismatch_Throws(CategoryGender categoryGender, Gender gender)
    {
        var membership = Active();

        Assert.Throws<CategoryGenderMismatchException>(() =>
            Enroll(membership, membership.Holder, Category(gender: categoryGender), gender: gender));
    }

    [Theory]
    [InlineData(13, true)]
    [InlineData(14, true)]
    [InlineData(12, false)]
    [InlineData(15, false)]
    public void Enroll_ChecksSportAgeRange(int sportAge, bool fits)
    {
        var membership = Active();
        var category = Category(minAge: 13, maxAge: 14);

        if (fits)
            Assert.Equal(EnrollmentStatus.Active, Enroll(membership, membership.Holder, category, sportAge: sportAge).Status);
        else
            Assert.Throws<CategoryAgeMismatchException>(() => Enroll(membership, membership.Holder, category, sportAge: sportAge));
    }

    [Theory]
    [InlineData(null, 10, 99, false)]
    [InlineData(18, null, 99, true)]
    [InlineData(18, null, 17, false)]
    [InlineData(null, 10, 0, true)]
    public void Enroll_OpenEndedAgeRange(int? minAge, int? maxAge, int sportAge, bool fits)
    {
        var membership = Active();
        var category = Category(minAge: minAge, maxAge: maxAge);

        if (fits)
            Assert.Equal(EnrollmentStatus.Active, Enroll(membership, membership.Holder, category, sportAge: sportAge).Status);
        else
            Assert.Throws<CategoryAgeMismatchException>(() => Enroll(membership, membership.Holder, category, sportAge: sportAge));
    }

    // --- Revisión --------------------------------------------------------------------------------

    [Fact]
    public void ApproveEnrollment_Pending_Activates()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: false);

        membership.ApproveEnrollment(enrollment, AdminId, Now);

        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Equal(AdminId, enrollment.ReviewedByUserId);
        Assert.NotNull(enrollment.ReviewedAt);
    }

    [Fact]
    public void ApproveEnrollment_AlreadyActive_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: true);

        Assert.Throws<EnrollmentInvalidStatusException>(() => membership.ApproveEnrollment(enrollment, AdminId, Now));
    }

    [Fact]
    public void ApproveEnrollment_OnSuspendedMembership_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: false);
        membership.Suspend();

        Assert.Throws<MembershipInvalidStatusException>(() => membership.ApproveEnrollment(enrollment, AdminId, Now));
    }

    [Fact]
    public void RejectEnrollment_Pending_RejectsWithTrimmedReason()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: false);

        membership.RejectEnrollment(enrollment, AdminId, "  Cupo completo ", Now);

        Assert.Equal(EnrollmentStatus.Rejected, enrollment.Status);
        Assert.Equal("Cupo completo", enrollment.RejectionReason);
        Assert.Equal(AdminId, enrollment.ReviewedByUserId);
        Assert.False(enrollment.IsLiving);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void RejectEnrollment_WithoutReason_Throws(string? reason)
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: false);

        Assert.Throws<RejectionReasonNullOrEmptyException>(() => membership.RejectEnrollment(enrollment, AdminId, reason!, Now));
        Assert.Equal(EnrollmentStatus.Pending, enrollment.Status);
    }

    [Fact]
    public void RejectEnrollment_ReasonTooLong_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: false);

        Assert.Throws<RejectionReasonMaxLengthException>(() =>
            membership.RejectEnrollment(enrollment, AdminId, new string('a', MembershipConstants.RejectionReasonMaxLength + 1), Now));
    }

    [Fact]
    public void RejectEnrollment_AlreadyActive_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: true);

        Assert.Throws<EnrollmentInvalidStatusException>(() => membership.RejectEnrollment(enrollment, AdminId, "Motivo", Now));
    }

    // --- Baja ------------------------------------------------------------------------------------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EndEnrollment_Living_Ends(bool byAdmin)
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: byAdmin);

        membership.EndEnrollment(enrollment, Now);

        Assert.Equal(EnrollmentStatus.Ended, enrollment.Status);
        Assert.NotNull(enrollment.EndedAt);
    }

    [Fact]
    public void EndEnrollment_Twice_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.EndEnrollment(enrollment, Now);

        Assert.Throws<EnrollmentInvalidStatusException>(() => membership.EndEnrollment(enrollment, Now));
    }

    [Fact]
    public void EndEnrollment_Rejected_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: false);
        membership.RejectEnrollment(enrollment, AdminId, "Motivo", Now);

        Assert.Throws<EnrollmentInvalidStatusException>(() => membership.EndEnrollment(enrollment, Now));
    }

    [Fact]
    public void EndEnrollment_OnSuspendedMembership_Succeeds()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.Suspend();

        membership.EndEnrollment(enrollment, Now);

        Assert.Equal(EnrollmentStatus.Ended, enrollment.Status);
    }

    [Fact]
    public void EndMember_KeepsFinishedEnrollmentsAsTheyWere()
    {
        var membership = Active();
        var rejected = Enroll(membership, membership.Holder, byAdmin: false);
        membership.RejectEnrollment(rejected, AdminId, "Motivo", Now);

        membership.Cancel(Now);

        Assert.Equal(EnrollmentStatus.Rejected, rejected.Status);
        Assert.Null(rejected.EndedAt);
    }

    // --- Cambio de categoría ---------------------------------------------------------------------

    [Fact]
    public void ChangeEnrollmentCategory_SameSport_KeepsEnrollment()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        var enrollment = Enroll(membership, membership.Holder, Category(sportId, minAge: 13, maxAge: 14), sportAge: 14);
        var id = enrollment.Id;
        var newCategory = Category(sportId, minAge: 15, maxAge: 16);

        membership.ChangeEnrollmentCategory(enrollment, newCategory, Gender.Female, sportAge: 15);

        Assert.Equal(id, enrollment.Id);
        Assert.Equal(newCategory.CategoryId, enrollment.CategoryId);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }

    [Fact]
    public void ChangeEnrollmentCategory_PendingEnrollment_StaysPending()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        var enrollment = Enroll(membership, membership.Holder, Category(sportId), byAdmin: false);

        membership.ChangeEnrollmentCategory(enrollment, Category(sportId), Gender.Female, sportAge: 14);

        Assert.Equal(EnrollmentStatus.Pending, enrollment.Status);
    }

    [Fact]
    public void ChangeEnrollmentCategory_OtherSport_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);

        Assert.Throws<CategorySportMismatchException>(() =>
            membership.ChangeEnrollmentCategory(enrollment, Category(), Gender.Female, sportAge: 14));
    }

    [Fact]
    public void ChangeEnrollmentCategory_NotFitting_ThrowsAndKeepsCategory()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        var enrollment = Enroll(membership, membership.Holder, Category(sportId));
        var categoryId = enrollment.CategoryId;

        Assert.Throws<CategoryAgeMismatchException>(() =>
            membership.ChangeEnrollmentCategory(enrollment, Category(sportId, minAge: 18), Gender.Female, sportAge: 14));
        Assert.Throws<CategoryGenderMismatchException>(() =>
            membership.ChangeEnrollmentCategory(enrollment, Category(sportId, gender: CategoryGender.Male), Gender.Female, sportAge: 14));
        Assert.Throws<CategoryNotAvailableException>(() =>
            membership.ChangeEnrollmentCategory(enrollment, Category(sportId, isAvailable: false), Gender.Female, sportAge: 14));
        Assert.Equal(categoryId, enrollment.CategoryId);
    }

    [Fact]
    public void ChangeEnrollmentCategory_EndedEnrollment_Throws()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        var enrollment = Enroll(membership, membership.Holder, Category(sportId));
        membership.EndEnrollment(enrollment, Now);

        Assert.Throws<EnrollmentInvalidStatusException>(() =>
            membership.ChangeEnrollmentCategory(enrollment, Category(sportId), Gender.Female, sportAge: 14));
    }

    [Fact]
    public void ChangeEnrollmentCategory_OnCancelledMembership_Throws()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        var enrollment = Enroll(membership, membership.Holder, Category(sportId));
        membership.Cancel(Now);

        Assert.Throws<MembershipInvalidStatusException>(() =>
            membership.ChangeEnrollmentCategory(enrollment, Category(sportId), Gender.Female, sportAge: 14));
    }
}
