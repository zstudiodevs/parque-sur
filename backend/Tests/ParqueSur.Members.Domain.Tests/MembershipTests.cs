using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

public class MembershipTests
{
    // --- Solicitud y alta ------------------------------------------------------------------------

    [Fact]
    public void Request_IsPendingWithPendingHolder()
    {
        var userId = Guid.NewGuid();

        var membership = Membership.Request(Guid.NewGuid(), PlanKind.Individual, userId, BornYearsAgo(30), userId, Today, Now);

        Assert.Equal(MembershipStatus.Pending, membership.Status);
        Assert.True(membership.IsLiving);
        var holder = Assert.Single(membership.Members);
        Assert.Same(holder, membership.Holder);
        Assert.True(holder.IsHolder);
        Assert.Equal(userId, holder.UserId);
        Assert.Equal(MemberStatus.Pending, holder.Status);
        Assert.Null(holder.ApprovedAt);
        Assert.Equal(membership.Id, holder.MembershipId);
    }

    [Fact]
    public void Request_FamilyPlanWithMinorHolder_Throws()
    {
        var turnsEighteenTomorrow = BornYearsAgo(18).AddDays(1);

        Assert.Throws<FamilyHolderMinAgeException>(() =>
            Membership.Request(Guid.NewGuid(), PlanKind.Family, Guid.NewGuid(), turnsEighteenTomorrow, Guid.NewGuid(), Today, Now));
    }

    [Fact]
    public void Request_FamilyPlanWithHolderTurningEighteenToday_Succeeds()
    {
        var membership = Membership.Request(
            Guid.NewGuid(), PlanKind.Family, Guid.NewGuid(), BornYearsAgo(18), Guid.NewGuid(), Today, Now);

        Assert.Equal(MembershipStatus.Pending, membership.Status);
    }

    [Fact]
    public void Request_IndividualPlanWithMinorHolder_Succeeds()
    {
        var membership = Membership.Request(Guid.NewGuid(), PlanKind.Individual, Guid.NewGuid(), BornYearsAgo(16), Guid.NewGuid(), Today, Now);

        Assert.Equal(MembershipStatus.Pending, membership.Status);
    }

    [Fact]
    public void CreateApproved_IsActiveWithActiveHolder()
    {
        var membership = Membership.CreateApproved(Guid.NewGuid(), PlanKind.Family, Guid.NewGuid(), BornYearsAgo(40), AdminId, Today, Now);

        Assert.Equal(MembershipStatus.Active, membership.Status);
        Assert.Equal(AdminId, membership.ReviewedByUserId);
        Assert.NotNull(membership.ReviewedAt);
        Assert.Equal(MemberStatus.Active, membership.Holder.Status);
        Assert.NotNull(membership.Holder.ApprovedAt);
    }

    // --- Transiciones de estado ------------------------------------------------------------------

    private static readonly Dictionary<string, (Action<Membership> Act, MembershipStatus[] AllowedFrom)> Transitions = new()
    {
        ["Approve"] = (m => m.Approve(AdminId, Now), [MembershipStatus.Pending]),
        ["Reject"] = (m => m.Reject(AdminId, "Motivo", Now), [MembershipStatus.Pending]),
        ["Withdraw"] = (m => m.Withdraw(Now), [MembershipStatus.Pending]),
        ["Suspend"] = (m => m.Suspend(), [MembershipStatus.Active]),
        ["Reactivate"] = (m => m.Reactivate(), [MembershipStatus.Suspended]),
        ["Cancel"] = (m => m.Cancel(Now), [MembershipStatus.Active, MembershipStatus.Suspended]),
    };

    public static TheoryData<string, MembershipStatus> InvalidTransitions()
    {
        TheoryData<string, MembershipStatus> data = [];
        foreach (var (name, transition) in Transitions)
            foreach (var status in Enum.GetValues<MembershipStatus>().Except(transition.AllowedFrom))
                data.Add(name, status);
        return data;
    }

    [Theory]
    [MemberData(nameof(InvalidTransitions))]
    public void Transition_FromNotAllowedStatus_Throws(string transition, MembershipStatus status)
    {
        var membership = InStatus(status);

        var exception = Assert.Throws<MembershipInvalidStatusException>(() => Transitions[transition].Act(membership));
        Assert.Equal(status, exception.Value);
        Assert.Equal(status, membership.Status);
    }

    [Theory]
    [InlineData("Approve", MembershipStatus.Pending, MembershipStatus.Active)]
    [InlineData("Reject", MembershipStatus.Pending, MembershipStatus.Rejected)]
    [InlineData("Withdraw", MembershipStatus.Pending, MembershipStatus.Withdrawn)]
    [InlineData("Suspend", MembershipStatus.Active, MembershipStatus.Suspended)]
    [InlineData("Reactivate", MembershipStatus.Suspended, MembershipStatus.Active)]
    [InlineData("Cancel", MembershipStatus.Active, MembershipStatus.Cancelled)]
    [InlineData("Cancel", MembershipStatus.Suspended, MembershipStatus.Cancelled)]
    public void Transition_FromAllowedStatus_ChangesStatus(string transition, MembershipStatus from, MembershipStatus to)
    {
        var membership = InStatus(from);

        Transitions[transition].Act(membership);

        Assert.Equal(to, membership.Status);
        Assert.Equal(to is MembershipStatus.Active or MembershipStatus.Suspended, membership.IsLiving);
    }

    [Fact]
    public void Approve_ActivatesPendingMembersOnly()
    {
        var membership = Pending();
        var pending = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: false, Now);
        var removed = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: false, Now);
        membership.RemoveMember(removed, Now);

        membership.Approve(AdminId, Now);

        Assert.Equal(MemberStatus.Active, membership.Holder.Status);
        Assert.Equal(MemberStatus.Active, pending.Status);
        Assert.NotNull(pending.ApprovedAt);
        Assert.Equal(MemberStatus.Removed, removed.Status);
        Assert.Null(removed.ApprovedAt);
        Assert.Equal(AdminId, membership.ReviewedByUserId);
        Assert.NotNull(membership.ReviewedAt);
        Assert.Null(membership.EndedAt);
    }

    [Fact]
    public void Reject_TrimsReasonRejectsMembersAndEnds()
    {
        var membership = Pending();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: false, Now);

        membership.Reject(AdminId, "  Faltan datos  ", Now);

        Assert.Equal("Faltan datos", membership.RejectionReason);
        Assert.Equal(MemberStatus.Rejected, membership.Holder.Status);
        Assert.Equal(MemberStatus.Rejected, member.Status);
        Assert.NotNull(membership.ReviewedAt);
        Assert.NotNull(membership.EndedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Reject_WithoutReason_Throws(string? reason)
    {
        var membership = Pending();

        Assert.Throws<RejectionReasonNullOrEmptyException>(() => membership.Reject(AdminId, reason!, Now));
        Assert.Equal(MembershipStatus.Pending, membership.Status);
    }

    [Fact]
    public void Reject_ReasonTooLong_Throws()
    {
        var membership = Pending();

        Assert.Throws<RejectionReasonMaxLengthException>(() =>
            membership.Reject(AdminId, new string('a', MembershipConstants.RejectionReasonMaxLength + 1), Now));
    }

    [Fact]
    public void Reject_ReasonAtMaxLength_Succeeds()
    {
        var membership = Pending();

        membership.Reject(AdminId, new string('a', MembershipConstants.RejectionReasonMaxLength), Now);

        Assert.Equal(MembershipStatus.Rejected, membership.Status);
    }

    [Fact]
    public void Withdraw_EndsMembers()
    {
        var membership = Pending();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: false, Now);

        membership.Withdraw(Now);

        Assert.All([membership.Holder, member], m =>
        {
            Assert.Equal(MemberStatus.Ended, m.Status);
            Assert.NotNull(m.RemovedAt);
            Assert.False(m.IsLiving);
        });
        Assert.NotNull(membership.EndedAt);
    }

    [Fact]
    public void Cancel_EndsLivingMembersAndTheirEnrollments()
    {
        var membership = Active();
        var enrollment = Enroll(membership, membership.Holder);
        var removed = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);
        membership.RemoveMember(removed, Now);

        membership.Cancel(Now);

        Assert.Equal(MemberStatus.Ended, membership.Holder.Status);
        Assert.Equal(EnrollmentStatus.Ended, enrollment.Status);
        Assert.Equal(MemberStatus.Removed, removed.Status);
        Assert.NotNull(membership.EndedAt);
    }

    [Fact]
    public void SuspendAndReactivate_KeepMembers()
    {
        var membership = Active();

        membership.Suspend();
        membership.Reactivate();

        Assert.Equal(MemberStatus.Active, membership.Holder.Status);
        Assert.Null(membership.EndedAt);
    }

    // --- Cambio de plan --------------------------------------------------------------------------

    [Fact]
    public void ChangePlan_ChangesPlanId()
    {
        var membership = Pending(PlanKind.Individual);
        var planId = Guid.NewGuid();

        membership.ChangePlan(planId, PlanKind.Family, BornYearsAgo(40), Today);

        Assert.Equal(planId, membership.PlanId);
    }

    [Fact]
    public void ChangePlan_ToIndividualWithSeveralLivingMembers_Throws()
    {
        var membership = Active();
        membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);

        Assert.Throws<IndividualPlanMemberLimitException>(() =>
            membership.ChangePlan(Guid.NewGuid(), PlanKind.Individual, BornYearsAgo(40), Today));
    }

    [Fact]
    public void ChangePlan_ToIndividualAfterRemovingOthers_Succeeds()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);
        membership.RemoveMember(member, Now);
        var planId = Guid.NewGuid();

        membership.ChangePlan(planId, PlanKind.Individual, BornYearsAgo(40), Today);

        Assert.Equal(planId, membership.PlanId);
    }

    [Fact]
    public void ChangePlan_ToFamilyWithMinorHolder_Throws()
    {
        var membership = Pending(PlanKind.Individual);

        Assert.Throws<FamilyHolderMinAgeException>(() =>
            membership.ChangePlan(Guid.NewGuid(), PlanKind.Family, BornYearsAgo(17), Today));
    }

    [Theory]
    [InlineData(MembershipStatus.Rejected)]
    [InlineData(MembershipStatus.Withdrawn)]
    [InlineData(MembershipStatus.Cancelled)]
    public void ChangePlan_OnEndedMembership_Throws(MembershipStatus status)
    {
        var membership = InStatus(status);

        Assert.Throws<MembershipInvalidStatusException>(() =>
            membership.ChangePlan(Guid.NewGuid(), PlanKind.Family, BornYearsAgo(40), Today));
    }

    // --- Miembros --------------------------------------------------------------------------------

    [Theory]
    [InlineData(MembershipStatus.Active, true, MemberStatus.Active)]
    [InlineData(MembershipStatus.Active, false, MemberStatus.Pending)]
    [InlineData(MembershipStatus.Pending, true, MemberStatus.Pending)]
    [InlineData(MembershipStatus.Pending, false, MemberStatus.Pending)]
    public void AddMemberWithAccount_StatusDependsOnWhoAddsIt(MembershipStatus membershipStatus, bool addedByAdmin, MemberStatus expected)
    {
        var membership = InStatus(membershipStatus);
        var userId = Guid.NewGuid();

        var member = membership.AddMemberWithAccount(userId, PlanKind.Family, addedByAdmin, Now);

        Assert.Equal(expected, member.Status);
        Assert.Equal(expected == MemberStatus.Active, member.ApprovedAt is not null);
        Assert.Equal(userId, member.UserId);
        Assert.True(member.HasAccount);
        Assert.False(member.IsHolder);
        Assert.Contains(member, membership.Members);
    }

    [Fact]
    public void AddMemberWithAccount_IndividualPlan_Throws()
    {
        var membership = Active(PlanKind.Individual);

        Assert.Throws<IndividualPlanMemberLimitException>(() =>
            membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Individual, addedByAdmin: true, Now));
    }

    [Fact]
    public void AddMemberWithAccount_UserAlreadyLivingInMembership_Throws()
    {
        var membership = Active();

        Assert.Throws<MemberAlreadyInMembershipException>(() =>
            membership.AddMemberWithAccount(membership.Holder.UserId!.Value, PlanKind.Family, addedByAdmin: true, Now));
    }

    [Fact]
    public void AddMemberWithAccount_UserPreviouslyRemoved_CanBeAddedAgain()
    {
        var membership = Active();
        var userId = Guid.NewGuid();
        membership.RemoveMember(membership.AddMemberWithAccount(userId, PlanKind.Family, addedByAdmin: true, Now), Now);

        var member = membership.AddMemberWithAccount(userId, PlanKind.Family, addedByAdmin: true, Now);

        Assert.Equal(MemberStatus.Active, member.Status);
    }

    [Theory]
    [InlineData(MembershipStatus.Suspended)]
    [InlineData(MembershipStatus.Cancelled)]
    public void AddMemberWithAccount_NotPendingOrActive_Throws(MembershipStatus status)
    {
        var membership = InStatus(status);

        Assert.Throws<MembershipInvalidStatusException>(() =>
            membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now));
    }

    [Fact]
    public void AddMinor_IndividualPlan_Throws()
    {
        var membership = Active(PlanKind.Individual);

        Assert.Throws<MinorRequiresFamilyPlanException>(() =>
            membership.AddMinor("Juana", "Pérez", BornYearsAgo(8), Gender.Female, PlanKind.Individual, addedByAdmin: true, Today, Now));
    }

    [Fact]
    public void AddMinor_OnActiveMembershipByAdmin_IsActiveWithoutAccount()
    {
        var membership = Active();

        var minor = membership.AddMinor("Juana", "Pérez", BornYearsAgo(8), Gender.Female, PlanKind.Family, addedByAdmin: true, Today, Now);

        Assert.Equal(MemberStatus.Active, minor.Status);
        Assert.False(minor.HasAccount);
        Assert.Equal(BornYearsAgo(8), minor.BirthDate);
        Assert.Equal(Gender.Female, minor.Gender);
    }

    [Fact]
    public void ApproveMember_ActivatesPendingMember()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: false, Now);

        membership.ApproveMember(member, Now);

        Assert.Equal(MemberStatus.Active, member.Status);
        Assert.NotNull(member.ApprovedAt);
    }

    [Fact]
    public void RejectMember_RejectsPendingMember()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: false, Now);

        membership.RejectMember(member);

        Assert.Equal(MemberStatus.Rejected, member.Status);
        Assert.False(member.IsLiving);
    }

    [Fact]
    public void ApproveMember_AlreadyActive_Throws()
    {
        var membership = Active();

        Assert.Throws<MemberInvalidStatusException>(() => membership.ApproveMember(membership.Holder, Now));
    }

    [Fact]
    public void ApproveOrRejectMember_OnPendingMembership_Throws()
    {
        var membership = Pending();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: false, Now);

        Assert.Throws<MembershipInvalidStatusException>(() => membership.ApproveMember(member, Now));
        Assert.Throws<MembershipInvalidStatusException>(() => membership.RejectMember(member));
    }

    [Fact]
    public void RemoveMember_Holder_Throws()
    {
        var membership = Active();

        Assert.Throws<HolderCannotBeRemovedException>(() => membership.RemoveMember(membership.Holder, Now));
    }

    [Fact]
    public void RemoveMember_EndsItsEnrollments()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);
        var enrollment = Enroll(membership, member);

        membership.RemoveMember(member, Now);

        Assert.Equal(MemberStatus.Removed, member.Status);
        Assert.NotNull(member.RemovedAt);
        Assert.Equal(EnrollmentStatus.Ended, enrollment.Status);
        Assert.Equal(MemberStatus.Active, membership.Holder.Status);
    }

    [Fact]
    public void RemoveMember_AlreadyRemoved_Throws()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);
        membership.RemoveMember(member, Now);

        Assert.Throws<MemberInvalidStatusException>(() => membership.RemoveMember(member, Now));
    }

    [Fact]
    public void RemoveMember_OnSuspendedMembership_Succeeds()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);
        membership.Suspend();

        membership.RemoveMember(member, Now);

        Assert.Equal(MemberStatus.Removed, member.Status);
    }

    [Fact]
    public void FindMember_ReturnsMemberOrNull()
    {
        var membership = Active();

        Assert.Same(membership.Holder, membership.FindMember(membership.Holder.Id));
        Assert.Null(membership.FindMember(Guid.NewGuid()));
    }

    [Fact]
    public void FindEnrollment_ReturnsMemberAndEnrollment()
    {
        var membership = Active();
        var member = membership.AddMemberWithAccount(Guid.NewGuid(), PlanKind.Family, addedByAdmin: true, Now);
        Enroll(membership, membership.Holder);
        var enrollment = Enroll(membership, member);

        var found = membership.FindEnrollment(enrollment.Id);

        Assert.NotNull(found);
        Assert.Same(member, found.Value.Member);
        Assert.Same(enrollment, found.Value.Enrollment);
        Assert.Null(membership.FindEnrollment(Guid.NewGuid()));
    }

    [Fact]
    public void Reject_WithMarkupInTheReason_ThrowsAndStaysPending()
    {
        var membership = Pending();

        Assert.Throws<MarkupNotAllowedException>(() => membership.Reject(Guid.NewGuid(), "Entra <a href=x>acá</a>", Now));
        Assert.Equal(MembershipStatus.Pending, membership.Status);
    }
}
