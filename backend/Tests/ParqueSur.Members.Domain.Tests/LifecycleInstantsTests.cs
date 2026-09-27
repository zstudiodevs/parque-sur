using ParqueSur.Members.Contracts.Enums;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

/// <summary>El dominio no lee el reloj: registra los hechos con el instante que recibe.</summary>
public class LifecycleInstantsTests
{
    private static readonly DateTime Later = Now.AddHours(5);

    [Fact]
    public void Request_RecordsRequestAndJoinInstants()
    {
        var membership = Pending();

        Assert.Equal((Now, Now), (membership.RequestedAt, membership.Holder.JoinedAt));
        Assert.Null(membership.Holder.ApprovedAt);
    }

    [Fact]
    public void Approve_RecordsReviewAndMemberApproval()
    {
        var membership = Pending();

        membership.Approve(AdminId, Later);

        Assert.Equal((Later, Later), (membership.ReviewedAt, membership.Holder.ApprovedAt));
    }

    [Fact]
    public void Cancel_RecordsEndOfMembershipMembersAndEnrollments()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);

        membership.Cancel(Later);

        Assert.Equal((Later, Later, Later), (membership.EndedAt, membership.Holder.RemovedAt, enrollment.EndedAt));
    }

    [Fact]
    public void Enrollment_RecordsRequestReviewAndEnd()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder, byAdmin: false);

        membership.ApproveEnrollment(enrollment, AdminId, Later);
        membership.EndEnrollment(enrollment, Later.AddDays(1));

        Assert.Equal((Now, Later, Later.AddDays(1)), (enrollment.RequestedAt, enrollment.ReviewedAt!.Value, enrollment.EndedAt!.Value));
        Assert.Equal(EnrollmentStatus.Ended, enrollment.Status);
    }
}
