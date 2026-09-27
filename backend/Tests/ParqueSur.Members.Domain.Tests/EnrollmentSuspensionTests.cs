using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

/// <summary>Las inscripciones siguen a la afiliación: se suspenden con ella y vuelven a su estado al reactivarla.</summary>
public class EnrollmentSuspensionTests
{
    [Fact]
    public void Suspend_SuspendsPendingAndActiveEnrollmentsRememberingTheirStatus()
    {
        var membership = Active();
        var active = Enroll(membership, membership.Holder, byAdmin: true);
        var pending = Enroll(membership, membership.Holder, byAdmin: false);

        membership.Suspend();

        Assert.All([active, pending], e =>
        {
            Assert.Equal(EnrollmentStatus.Suspended, e.Status);
            Assert.True(e.IsLiving);
        });
        Assert.Equal(EnrollmentStatus.Active, active.SuspendedFromStatus);
        Assert.Equal(EnrollmentStatus.Pending, pending.SuspendedFromStatus);
    }

    [Fact]
    public void Suspend_LeavesFinishedEnrollmentsAsTheyWere()
    {
        var membership = Active();
        var ended = Enroll(membership, membership.Holder);
        membership.EndEnrollment(ended, Now);
        var rejected = Enroll(membership, membership.Holder, byAdmin: false);
        membership.RejectEnrollment(rejected, AdminId, "Cupo completo", Now);

        membership.Suspend();

        Assert.Equal((EnrollmentStatus.Ended, EnrollmentStatus.Rejected), (ended.Status, rejected.Status));
        Assert.Null(ended.SuspendedFromStatus);
    }

    [Fact]
    public void Suspend_AlsoSuspendsEnrollmentsOfOtherMembers()
    {
        var membership = Active();
        var minor = membership.AddMinor("Lucía", "Pérez", BornYearsAgo(8), Gender.Female, PlanKind.Family, addedByAdmin: true, Today, Now);
        var enrollment = Enroll(membership, minor);

        membership.Suspend();

        Assert.Equal(EnrollmentStatus.Suspended, enrollment.Status);
    }

    [Fact]
    public void Reactivate_RestoresEachEnrollmentStatus()
    {
        var membership = Active();
        var active = Enroll(membership, membership.Holder, byAdmin: true);
        var pending = Enroll(membership, membership.Holder, byAdmin: false);
        membership.Suspend();

        membership.Reactivate();

        Assert.Equal((EnrollmentStatus.Active, EnrollmentStatus.Pending), (active.Status, pending.Status));
        Assert.Null(active.SuspendedFromStatus);
        Assert.Null(pending.SuspendedFromStatus);
    }

    [Fact]
    public void Reactivate_ThenPendingEnrollmentCanBeApproved()
    {
        var membership = Active();
        var pending = Enroll(membership, membership.Holder, byAdmin: false);
        membership.Suspend();
        membership.Reactivate();

        membership.ApproveEnrollment(pending, AdminId, Now);

        Assert.Equal(EnrollmentStatus.Active, pending.Status);
    }

    [Fact]
    public void SuspendedEnrollment_CannotBeApprovedOrRejected()
    {
        var membership = Active();
        var pending = Enroll(membership, membership.Holder, byAdmin: false);
        membership.Suspend();

        Assert.Throws<MembershipInvalidStatusException>(() => membership.ApproveEnrollment(pending, AdminId, Now));
        Assert.Throws<MembershipInvalidStatusException>(() => membership.RejectEnrollment(pending, AdminId, "Motivo", Now));
    }

    [Fact]
    public void SuspendedEnrollment_StillReservesTheSport()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        Enroll(membership, membership.Holder, Category(sportId));
        membership.Suspend();
        membership.Reactivate();

        // Volvió a su estado: sigue sin poder pedirse otra inscripción al mismo deporte
        Assert.Throws<EnrollmentAlreadyExistsException>(() => Enroll(membership, membership.Holder, Category(sportId)));
    }

    [Fact]
    public void EndEnrollment_WhileSuspended_EndsAndDoesNotComeBack()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        membership.Suspend();

        membership.EndEnrollment(enrollment, Now);
        membership.Reactivate();

        Assert.Equal(EnrollmentStatus.Ended, enrollment.Status);
        Assert.Null(enrollment.SuspendedFromStatus);
        Assert.NotNull(enrollment.EndedAt);
    }

    [Fact]
    public void ChangeCategory_WhileSuspended_KeepsItSuspended()
    {
        var membership = Active();
        var sportId = Guid.NewGuid();
        var enrollment = Enroll(membership, membership.Holder, Category(sportId));
        membership.Suspend();
        var newCategory = Category(sportId);

        membership.ChangeEnrollmentCategory(enrollment, newCategory, Gender.Female, sportAge: 14);

        Assert.Equal((EnrollmentStatus.Suspended, newCategory.CategoryId), (enrollment.Status, enrollment.CategoryId));
    }

    [Fact]
    public void Cancel_WhileSuspended_EndsSuspendedEnrollments()
    {
        var membership = Active();
        var active = Enroll(membership, membership.Holder, byAdmin: true);
        var pending = Enroll(membership, membership.Holder, byAdmin: false);
        membership.Suspend();

        membership.Cancel(Now);

        Assert.All([active, pending], e =>
        {
            Assert.Equal(EnrollmentStatus.Ended, e.Status);
            Assert.Null(e.SuspendedFromStatus);
            Assert.False(e.IsLiving);
        });
    }

    [Fact]
    public void RemoveMember_WhileSuspended_EndsItsEnrollments()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);
        var enrollment = Enroll(membership, member);
        membership.Suspend();

        membership.RemoveMember(member, Now);
        membership.Reactivate();

        Assert.Equal(EnrollmentStatus.Ended, enrollment.Status);
    }
}
