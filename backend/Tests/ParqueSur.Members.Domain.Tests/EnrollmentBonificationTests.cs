using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

/// <summary>El club puede bonificar el arancel de un deporte: la inscripción sigue igual, pero no se cobra.</summary>
public class EnrollmentBonificationTests
{
    [Fact]
    public void Create_IsNotBonified()
    {
        var membership = Active();

        var enrollment = Enroll(membership, membership.Holder);

        Assert.False(enrollment.IsBonified);
        Assert.Null(enrollment.BonifiedAt);
        Assert.Null(enrollment.BonifiedByUserId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Bonify_LivingEnrollment_RecordsWhenAndWho(bool byAdmin)
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: byAdmin);

        membership.BonifyEnrollment(enrollment, AdminId, Now);

        Assert.True(enrollment.IsBonified);
        Assert.Equal(Now, enrollment.BonifiedAt);
        Assert.Equal(AdminId, enrollment.BonifiedByUserId);
        Assert.Equal(byAdmin ? EnrollmentStatus.Active : EnrollmentStatus.Pending, enrollment.Status);
    }

    [Fact]
    public void Bonify_AlreadyBonified_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.BonifyEnrollment(enrollment, AdminId, Now);

        Assert.Throws<EnrollmentAlreadyBonifiedException>(() => membership.BonifyEnrollment(enrollment, AdminId, Now));
    }

    [Fact]
    public void Bonify_EndedEnrollment_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.EndEnrollment(enrollment, Now);

        Assert.Throws<EnrollmentInvalidStatusException>(() => membership.BonifyEnrollment(enrollment, AdminId, Now));
        Assert.False(enrollment.IsBonified);
    }

    [Fact]
    public void Bonify_RejectedEnrollment_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: false);
        membership.RejectEnrollment(enrollment, AdminId, "Cupo completo", Now);

        Assert.Throws<EnrollmentInvalidStatusException>(() => membership.BonifyEnrollment(enrollment, AdminId, Now));
    }

    [Fact]
    public void Bonify_SuspendedMembership_IsAllowed()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.Suspend();

        membership.BonifyEnrollment(enrollment, AdminId, Now);

        Assert.True(enrollment.IsBonified);
        Assert.Equal(EnrollmentStatus.Suspended, enrollment.Status);
    }

    [Fact]
    public void Bonify_CancelledMembership_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.Cancel(Now);

        Assert.Throws<MembershipInvalidStatusException>(() => membership.BonifyEnrollment(enrollment, AdminId, Now));
    }

    [Fact]
    public void RemoveBonification_ClearsIt()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.BonifyEnrollment(enrollment, AdminId, Now);

        membership.RemoveEnrollmentBonification(enrollment);

        Assert.False(enrollment.IsBonified);
        Assert.Null(enrollment.BonifiedAt);
        Assert.Null(enrollment.BonifiedByUserId);
    }

    [Fact]
    public void RemoveBonification_NotBonified_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);

        Assert.Throws<EnrollmentNotBonifiedException>(() => membership.RemoveEnrollmentBonification(enrollment));
    }

    [Fact]
    public void RemoveBonification_CancelledMembership_Throws()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.BonifyEnrollment(enrollment, AdminId, Now);
        membership.Cancel(Now);

        Assert.Throws<MembershipInvalidStatusException>(() => membership.RemoveEnrollmentBonification(enrollment));
    }

    [Fact]
    public void Bonification_SurvivesCategoryChangeAndSuspension()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        var enrollment = Enroll(membership, membership.Holder, Category(sportId));
        membership.BonifyEnrollment(enrollment, AdminId, Now);

        membership.ChangeEnrollmentCategory(enrollment, Category(sportId), Gender.Female, sportAge: 14);
        membership.Suspend();
        membership.Reactivate();

        Assert.True(enrollment.IsBonified);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }
}
