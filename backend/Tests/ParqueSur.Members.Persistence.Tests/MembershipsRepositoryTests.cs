using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Members.Persistence.Extensions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Tests;

public class MembershipsRepositoryTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    // --- Alta ------------------------------------------------------------------------------------

    [Fact]
    public async Task CreateMembership_Request_IsPendingWithoutNumbers()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();

        var created = await Request(plan.Id, userId);

        var read = await Get(created.Id);
        Assert.Equal((created.Id, created.RequestedAt), (read.Id, read.RequestedAt));
        Assert.Equal(MembershipStatus.Pending, read.Status);
        Assert.Equal((plan.Id, plan.Name, PlanKind.Family), (read.Plan.Id, read.Plan.Name, read.Plan.Kind));
        Assert.Equal(plan.CurrentFee, read.CurrentFee);
        Assert.Equal(plan.CurrentFee!.Amount, read.MonthlyTotal);
        Assert.Null(read.ReviewedAt);
        var holder = Assert.Single(read.Members);
        Assert.Equal((userId, true, MemberStatus.Pending, (long?)null), (holder.UserId, holder.IsHolder, holder.Status, holder.MemberNumber));
    }

    [Fact]
    public async Task CreateMembership_ByAdmin_IsActiveAndHolderNumbered()
    {
        var plan = await CreatePlan();

        var created = await CreateApproved(plan.Id);

        var read = await Get(created.Id);
        Assert.Equal(MembershipStatus.Active, read.Status);
        Assert.NotNull(read.ReviewedAt);
        Assert.Equal(MemberStatus.Active, read.Members[0].Status);
        Assert.NotNull(read.Members[0].MemberNumber);
    }

    [Fact]
    public async Task CreateMembership_PlanWithoutFee_TotalIsZero()
    {
        var plan = await CreatePlan(fee: null);

        var created = await Request(plan.Id);

        Assert.Null(created.CurrentFee);
        Assert.Equal(0, created.MonthlyTotal);
    }

    [Fact]
    public async Task CreateMembership_InactivePlan_Throws()
    {
        var plan = await CreatePlan();
        await Plans(r => r.SetPlanActive(plan.Id, false, CancellationToken.None));

        await Assert.ThrowsAsync<PlanNotAvailableException>(() => Request(plan.Id));
        await Assert.ThrowsAsync<PlanNotAvailableException>(() => CreateApproved(plan.Id));
    }

    [Fact]
    public async Task CreateMembership_NonPublicPlan_OnlyByAdmin()
    {
        var plan = await CreatePlan("Personal bonificado", PlanKind.Individual, isPublic: false, fee: 0);

        await Assert.ThrowsAsync<PlanNotAvailableException>(() => Request(plan.Id));
        Assert.Equal(MembershipStatus.Active, (await CreateApproved(plan.Id)).Status);
    }

    [Fact]
    public async Task CreateMembership_UnknownPlan_Throws() =>
        await Assert.ThrowsAsync<PlanNotFoundException>(() => Request(Guid.NewGuid()));

    [Fact]
    public async Task CreateMembership_DomainRuleViolated_ThrowsAndSavesNothing()
    {
        var plan = await CreatePlan();

        await Assert.ThrowsAsync<FamilyHolderMinAgeException>(() => Request(plan.Id, holderBirthDate: Today.AddYears(-17)));

        Assert.Equal(0, await Db(db => db.Memberships.CountAsync()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateMembership_UserWithLivingMembership_Throws(bool asHolder)
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        if (asHolder)
            await Request(plan.Id, userId);
        else
            await AddAccountMember((await CreateApproved(plan.Id)).Id, userId, byAdmin: true);

        await Assert.ThrowsAsync<UserAlreadyMemberException>(() => Request(plan.Id, userId));
        await Assert.ThrowsAsync<UserAlreadyMemberException>(() => CreateApproved(plan.Id, userId));
    }

    [Fact]
    public async Task CreateMembership_AfterPreviousOneEnded_Succeeds()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        var first = await CreateApproved(plan.Id, userId);
        await Memberships(r => r.Cancel(first.Id, CancellationToken.None));

        var second = await Request(plan.Id, userId);

        Assert.Equal(MembershipStatus.Pending, second.Status);
    }

    [Fact]
    public async Task CreateMembership_Concurrent_OnlyOneLivingMembership()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();

        var results = await Task.WhenAll(
            Record.ExceptionAsync(() => Request(plan.Id, userId)).AsTask(),
            Record.ExceptionAsync(() => Request(plan.Id, userId)).AsTask());

        // Uno gana; el otro choca con la validación previa o con el índice único filtrado de Members.UserId (409 igual)
        Assert.Single(results, e => e is null);
        Assert.Single(results, e => e is ConflictException);
        Assert.Equal(1, await Db(db => db.Memberships.CountAsync()));
    }

    [Fact]
    public async Task UniqueIndex_SecondLivingMembershipOfSameUser_IsTranslatedToConflict()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        await Request(plan.Id, userId);

        // Sin pasar por la validación del repositorio: solo queda el índice filtrado de la BD
        await Assert.ThrowsAsync<MembersUniqueConstraintException>(() => Db(async db =>
        {
            db.Memberships.Add(Membership.Request(plan.Id, PlanKind.Family, userId, AdultBirthDate, userId, Today, Fixture.Clock.UtcNow));
            await db.SaveChangesChecked(CancellationToken.None);
            return true;
        }));
    }

    // --- Números de socio ------------------------------------------------------------------------

    [Fact]
    public async Task Approve_NumbersHolderFirstThenByJoinDate()
    {
        var plan = await CreatePlan();
        var holderId = Guid.NewGuid();
        var adultId = Guid.NewGuid();
        var membership = await Request(plan.Id, holderId);
        await AddAccountMember(membership.Id, adultId, byAdmin: false);
        await AddMinor(membership.Id, "Lucía", byAdmin: false);
        // El adulto figura como sumado antes que el titular: igual el titular lleva el primer número
        await Db(db => db.Members
            .Where(m => m.UserId == adultId)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.JoinedAt, Fixture.Clock.UtcNow.AddDays(-1))));

        var approved = await Approve(membership.Id);

        var holder = Member(approved, holderId).MemberNumber!.Value;
        var adult = Member(approved, adultId).MemberNumber!.Value;
        var minor = Minor(approved, "Lucía").MemberNumber!.Value;
        Assert.True(holder < adult && adult < minor, $"Expected holder < adult < minor, got {holder}, {adult}, {minor}");
    }

    [Fact]
    public async Task MemberNumbers_AreUniqueAcrossMemberships()
    {
        var plan = await CreatePlan();

        var numbers = new List<long>();
        for (var i = 0; i < 3; i++)
            numbers.Add((await CreateApproved(plan.Id)).Members[0].MemberNumber!.Value);

        Assert.Equal(numbers.Order(), numbers);
        Assert.Equal(3, numbers.Distinct().Count());
    }

    [Fact]
    public async Task MemberNumbers_AreKeptThroughSuspensionAndCancellation()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var number = membership.Members[0].MemberNumber;

        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));
        await Memberships(r => r.Reactivate(membership.Id, CancellationToken.None));
        await Memberships(r => r.Cancel(membership.Id, CancellationToken.None));

        Assert.Equal(number, (await Get(membership.Id)).Members[0].MemberNumber);
    }

    [Fact]
    public async Task MemberNumbers_NotAssignedToRejectedMembers()
    {
        var plan = await CreatePlan();
        var membership = await Request(plan.Id);
        var rejected = await Memberships(r => r.Reject(membership.Id, AdminId, "Faltan datos", CancellationToken.None));

        Assert.Null(rejected.Members[0].MemberNumber);
    }

    [Fact]
    public async Task AddMember_ByAdminToActive_IsNumberedAtOnce()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var userId = Guid.NewGuid();

        var updated = await AddAccountMember(membership.Id, userId, byAdmin: true);

        var member = Member(updated, userId);
        Assert.Equal(MemberStatus.Active, member.Status);
        Assert.True(member.MemberNumber > updated.Members[0].MemberNumber);
    }

    // --- Lectura ---------------------------------------------------------------------------------

    [Fact]
    public async Task GetMembership_Unknown_Throws() =>
        await Assert.ThrowsAsync<MembershipNotFoundException>(() => Get(Guid.NewGuid()));

    [Fact]
    public async Task GetMembership_HolderFirstAndLatestEnrollmentFirst()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        await AddMinor(membership.Id, "Lucía");
        var holderId = membership.Members[0].Id;
        var first = LastEnrollment(await Enroll(membership.Id, holderId), holderId);
        var second = LastEnrollment(await Enroll(membership.Id, holderId), holderId);

        var read = await Get(membership.Id);

        Assert.True(read.Members[0].IsHolder);
        Assert.Equal("Lucía", read.Members[1].FirstName);
        Assert.Equal([second.Id, first.Id], read.Members[0].Enrollments.Select(e => e.Id));
    }

    [Fact]
    public async Task GetCurrentMembershipOfUser_NeverMember_ReturnsNull() =>
        Assert.Null(await Memberships(r => r.GetCurrentMembershipOfUser(Guid.NewGuid(), CancellationToken.None)));

    [Fact]
    public async Task GetCurrentMembershipOfUser_ReturnsLivingOneAsHolderOrMember()
    {
        var plan = await CreatePlan();
        var holderId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var membership = await CreateApproved(plan.Id, holderId);
        await AddAccountMember(membership.Id, memberId, byAdmin: false);

        Assert.Equal(membership.Id, (await Memberships(r => r.GetCurrentMembershipOfUser(holderId, CancellationToken.None)))?.Id);
        Assert.Equal(membership.Id, (await Memberships(r => r.GetCurrentMembershipOfUser(memberId, CancellationToken.None)))?.Id);
    }

    [Fact]
    public async Task GetCurrentMembershipOfUser_WithoutLivingOne_ReturnsLatestAsHolder()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        var rejected = await Request(plan.Id, userId);
        await Memberships(r => r.Reject(rejected.Id, AdminId, "Faltan datos", CancellationToken.None));
        var withdrawn = await Request(plan.Id, userId);
        await Memberships(r => r.Withdraw(withdrawn.Id, CancellationToken.None));
        // Fue miembro (no titular) de otra que terminó después: no cuenta
        var other = await CreateApproved(plan.Id);
        await AddAccountMember(other.Id, userId, byAdmin: true);
        await Memberships(r => r.Cancel(other.Id, CancellationToken.None));

        var current = await Memberships(r => r.GetCurrentMembershipOfUser(userId, CancellationToken.None));

        Assert.Equal(withdrawn.Id, current?.Id);
        Assert.Equal(MembershipStatus.Withdrawn, current?.Status);
    }

    // --- Cambios de estado -----------------------------------------------------------------------

    [Fact]
    public async Task Approve_ActivatesMembershipAndPendingMembers()
    {
        var plan = await CreatePlan();
        var membership = await Request(plan.Id);
        await AddMinor(membership.Id, byAdmin: false);

        await Approve(membership.Id);

        var read = await Get(membership.Id);
        Assert.Equal(MembershipStatus.Active, read.Status);
        Assert.All(read.Members, m => Assert.Equal(MemberStatus.Active, m.Status));
        Assert.Equal(AdminId, await Db(db => db.Memberships.Where(m => m.Id == membership.Id).Select(m => m.ReviewedByUserId).SingleAsync()));
    }

    [Fact]
    public async Task Approve_WithNewPlan_ChangesPlan()
    {
        var individual = await CreatePlan("Individual", PlanKind.Individual, fee: 6000);
        var family = await CreatePlan("Grupo familiar");
        var membership = await Request(individual.Id);

        var approved = await Approve(membership.Id, family.Id);

        Assert.Equal((family.Id, PlanKind.Family), (approved.Plan.Id, approved.Plan.Kind));
        Assert.Equal(10000, (await Get(membership.Id)).MonthlyTotal);
    }

    [Fact]
    public async Task Approve_WithInactiveOrUnknownPlan_ThrowsAndKeepsPending()
    {
        var plan = await CreatePlan();
        var inactive = await CreatePlan("Viejo", PlanKind.Family);
        await Plans(r => r.SetPlanActive(inactive.Id, false, CancellationToken.None));
        var membership = await Request(plan.Id);

        await Assert.ThrowsAsync<PlanNotAvailableException>(() => Approve(membership.Id, inactive.Id));
        await Assert.ThrowsAsync<PlanNotFoundException>(() => Approve(membership.Id, Guid.NewGuid()));

        Assert.Equal(MembershipStatus.Pending, (await Get(membership.Id)).Status);
    }

    // --- Cambio de plan ----------------------------------------------------------------------------

    [Theory]
    [InlineData(MembershipStatus.Active)]
    [InlineData(MembershipStatus.Suspended)]
    public async Task ChangePlan_ToBonifiedPlan_PersistsAndStopsChargingThePlanFee(MembershipStatus status)
    {
        var individual = await CreatePlan("Individual", PlanKind.Individual, fee: 6000);
        var staff = await CreatePlan("Secretaría", PlanKind.Individual, isPublic: false, fee: 30000, isBonified: true);
        var membership = await CreateApproved(individual.Id);
        if (status == MembershipStatus.Suspended)
            await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));

        var changed = await Memberships(r => r.ChangePlan(membership.Id, staff.Id, AdultBirthDate, CancellationToken.None));

        Assert.Equal((staff.Id, true, status), (changed.Plan.Id, changed.Plan.IsBonified, changed.Status));
        var read = await Get(membership.Id);
        Assert.Equal((staff.Id, 30000m, 0m), (read.Plan.Id, read.CurrentFee!.Amount, read.MonthlyTotal));
        Assert.Equal(membership.Members[0].MemberNumber, read.Members[0].MemberNumber);
    }

    [Fact]
    public async Task ChangePlan_SamePlan_ChangesNothing()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);

        var result = await Memberships(r => r.ChangePlan(membership.Id, plan.Id, AdultBirthDate, CancellationToken.None));

        Assert.Equal(plan.Id, result.Plan.Id);
    }

    [Fact]
    public async Task ChangePlan_InactiveOrUnknownPlan_ThrowsAndKeepsThePlan()
    {
        var plan = await CreatePlan();
        var inactive = await CreatePlan("Viejo", PlanKind.Family);
        await Plans(r => r.SetPlanActive(inactive.Id, false, CancellationToken.None));
        var membership = await CreateApproved(plan.Id);

        await Assert.ThrowsAsync<PlanNotAvailableException>(() =>
            Memberships(r => r.ChangePlan(membership.Id, inactive.Id, AdultBirthDate, CancellationToken.None)));
        await Assert.ThrowsAsync<PlanNotFoundException>(() =>
            Memberships(r => r.ChangePlan(membership.Id, Guid.NewGuid(), AdultBirthDate, CancellationToken.None)));

        Assert.Equal(plan.Id, (await Get(membership.Id)).Plan.Id);
    }

    [Fact]
    public async Task ChangePlan_ToIndividualWithSeveralMembers_Throws()
    {
        var family = await CreatePlan();
        var individual = await CreatePlan("Individual", PlanKind.Individual);
        var membership = await CreateApproved(family.Id);
        await AddMinor(membership.Id);

        await Assert.ThrowsAsync<IndividualPlanMemberLimitException>(() =>
            Memberships(r => r.ChangePlan(membership.Id, individual.Id, AdultBirthDate, CancellationToken.None)));
    }

    [Fact]
    public async Task ChangePlan_CancelledMembership_Throws()
    {
        var plan = await CreatePlan();
        var other = await CreatePlan("Individual", PlanKind.Individual);
        var membership = await CreateApproved(plan.Id);
        await Memberships(r => r.Cancel(membership.Id, CancellationToken.None));

        await Assert.ThrowsAsync<MembershipInvalidStatusException>(() =>
            Memberships(r => r.ChangePlan(membership.Id, other.Id, AdultBirthDate, CancellationToken.None)));
    }

    [Fact]
    public async Task Reject_PersistsReasonAndRejectsMembers()
    {
        var plan = await CreatePlan();
        var membership = await Request(plan.Id);

        await Memberships(r => r.Reject(membership.Id, AdminId, "  Faltan datos ", CancellationToken.None));

        var read = await Get(membership.Id);
        Assert.Equal((MembershipStatus.Rejected, "Faltan datos"), (read.Status, read.RejectionReason));
        Assert.Equal(MemberStatus.Rejected, read.Members[0].Status);
    }

    [Fact]
    public async Task Withdraw_EndsMembers()
    {
        var plan = await CreatePlan();
        var membership = await Request(plan.Id);

        await Memberships(r => r.Withdraw(membership.Id, CancellationToken.None));

        var read = await Get(membership.Id);
        Assert.Equal((MembershipStatus.Withdrawn, MemberStatus.Ended), (read.Status, read.Members[0].Status));
    }

    [Fact]
    public async Task SuspendAndReactivate_Persist()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);

        await Memberships(r => r.Suspend(membership.Id, CancellationToken.None));
        Assert.Equal(MembershipStatus.Suspended, (await Get(membership.Id)).Status);

        await Memberships(r => r.Reactivate(membership.Id, CancellationToken.None));
        Assert.Equal(MembershipStatus.Active, (await Get(membership.Id)).Status);
    }

    [Fact]
    public async Task Cancel_EndsMembersAndEnrollments()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        await Enroll(membership.Id, membership.Members[0].Id);

        await Memberships(r => r.Cancel(membership.Id, CancellationToken.None));

        var read = await Get(membership.Id);
        Assert.Equal(MembershipStatus.Cancelled, read.Status);
        Assert.Equal(MemberStatus.Ended, read.Members[0].Status);
        Assert.Equal(EnrollmentStatus.Ended, read.Members[0].Enrollments[0].Status);
        Assert.NotNull(await Db(db => db.Memberships.Where(m => m.Id == membership.Id).Select(m => m.EndedAt).SingleAsync()));
    }

    [Fact]
    public async Task InvalidTransition_ThrowsAndPersistsNothing()
    {
        var plan = await CreatePlan();
        var membership = await Request(plan.Id);

        await Assert.ThrowsAsync<MembershipInvalidStatusException>(() => Memberships(r => r.Suspend(membership.Id, CancellationToken.None)));

        Assert.Equal(MembershipStatus.Pending, (await Get(membership.Id)).Status);
    }

    [Fact]
    public async Task StatusChange_UnknownMembership_Throws() =>
        await Assert.ThrowsAsync<MembershipNotFoundException>(() => Memberships(r => r.Cancel(Guid.NewGuid(), CancellationToken.None)));

    // --- Miembros --------------------------------------------------------------------------------

    [Fact]
    public async Task AddMemberWithAccount_ByHolder_IsPending()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var userId = Guid.NewGuid();

        await AddAccountMember(membership.Id, userId, byAdmin: false);

        var member = Member(await Get(membership.Id), userId);
        Assert.Equal((MemberStatus.Pending, false, (long?)null), (member.Status, member.IsHolder, member.MemberNumber));
    }

    [Fact]
    public async Task AddMemberWithAccount_UserLivingInAnotherMembership_Throws()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        await Request(plan.Id, userId);
        var other = await CreateApproved(plan.Id);

        await Assert.ThrowsAsync<UserAlreadyMemberException>(() => AddAccountMember(other.Id, userId, byAdmin: true));
    }

    [Fact]
    public async Task AddMemberWithAccount_AlreadyInThisMembership_ThrowsDomainRuleFirst()
    {
        var plan = await CreatePlan();
        var userId = Guid.NewGuid();
        var membership = await CreateApproved(plan.Id, userId);

        await Assert.ThrowsAsync<MemberAlreadyInMembershipException>(() => AddAccountMember(membership.Id, userId, byAdmin: true));
    }

    [Fact]
    public async Task AddMemberWithAccount_IndividualPlan_Throws()
    {
        var plan = await CreatePlan("Individual", PlanKind.Individual);
        var membership = await CreateApproved(plan.Id);

        await Assert.ThrowsAsync<IndividualPlanMemberLimitException>(() => AddAccountMember(membership.Id, Guid.NewGuid(), byAdmin: true));
    }

    [Fact]
    public async Task AddMinor_PersistsOwnData()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var birthDate = Today.AddYears(-9);

        await Memberships(r => r.AddMinor(
            membership.Id, new AddMinorRequest("Lucía", "Pérez", birthDate, Gender.Female), true, CancellationToken.None));

        var minor = Minor(await Get(membership.Id), "Lucía");
        Assert.Equal(
            ("Pérez", birthDate, Gender.Female, MemberStatus.Active, (Guid?)null),
            (minor.LastName, minor.BirthDate, minor.Gender, minor.Status, minor.UserId));
        Assert.NotNull(minor.MemberNumber);
    }

    [Fact]
    public async Task AddMinor_IndividualPlan_Throws()
    {
        var plan = await CreatePlan("Individual", PlanKind.Individual);
        var membership = await CreateApproved(plan.Id);

        await Assert.ThrowsAsync<MinorRequiresFamilyPlanException>(() => AddMinor(membership.Id));
    }

    [Fact]
    public async Task ApproveMember_ActivatesAndNumbers()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var userId = Guid.NewGuid();
        var memberId = Member(await AddAccountMember(membership.Id, userId, byAdmin: false), userId).Id;

        await Memberships(r => r.ApproveMember(membership.Id, memberId, CancellationToken.None));

        var member = Member(await Get(membership.Id), userId);
        Assert.Equal(MemberStatus.Active, member.Status);
        Assert.NotNull(member.MemberNumber);
    }

    [Fact]
    public async Task RejectMember_PersistsWithoutNumber()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var userId = Guid.NewGuid();
        var memberId = Member(await AddAccountMember(membership.Id, userId, byAdmin: false), userId).Id;

        await Memberships(r => r.RejectMember(membership.Id, memberId, CancellationToken.None));

        var member = Member(await Get(membership.Id), userId);
        Assert.Equal((MemberStatus.Rejected, (long?)null), (member.Status, member.MemberNumber));
    }

    [Fact]
    public async Task RemoveMember_PersistsAndFreesTheUser()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);
        var userId = Guid.NewGuid();
        var memberId = Member(await AddAccountMember(membership.Id, userId, byAdmin: true), userId).Id;
        await Enroll(membership.Id, memberId);

        await Memberships(r => r.RemoveMember(membership.Id, memberId, CancellationToken.None));

        var member = Member(await Get(membership.Id), userId);
        Assert.Equal((MemberStatus.Removed, EnrollmentStatus.Ended), (member.Status, member.Enrollments[0].Status));
        Assert.Equal(MembershipStatus.Pending, (await Request(plan.Id, userId)).Status);
    }

    [Fact]
    public async Task RemoveMember_Holder_Throws()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);

        await Assert.ThrowsAsync<HolderCannotBeRemovedException>(() =>
            Memberships(r => r.RemoveMember(membership.Id, membership.Members[0].Id, CancellationToken.None)));
    }

    [Fact]
    public async Task MemberChange_UnknownMember_Throws()
    {
        var plan = await CreatePlan();
        var membership = await CreateApproved(plan.Id);

        await Assert.ThrowsAsync<MemberNotFoundException>(() =>
            Memberships(r => r.ApproveMember(membership.Id, Guid.NewGuid(), CancellationToken.None)));
        await Assert.ThrowsAsync<MemberNotFoundException>(() =>
            Memberships(r => r.RemoveMember(membership.Id, Guid.NewGuid(), CancellationToken.None)));
    }
}
