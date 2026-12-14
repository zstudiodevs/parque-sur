using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Application.Tests;

/// <summary>Administración de afiliaciones (Admin).</summary>
public class MembershipsAdminServiceTests : MembersServiceTest
{
    private readonly IMembershipsService service;

    public MembershipsAdminServiceTests()
    {
        service = MembershipsService();
    }

    [Fact]
    public async Task Get_ReturnsEnrichedMembership()
    {
        var user = User("Juana");
        GivenUsers(user);
        var membership = Membership(10000, AccountMember(user.Id, isHolder: true));
        memberships.GetMembership(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Assert.Equal("Juana", Success(await service.GetAsync(membership.Id, Ct)).Members[0].FirstName);
    }

    [Fact]
    public async Task Get_Unknown_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        memberships.GetMembership(id, Arg.Any<CancellationToken>()).ThrowsAsync(new MembershipNotFoundException(id));

        AssertFailure(await service.GetAsync(id, Ct), OperationErrorType.NotFound, "MembershipNotFound");
    }

    // --- Alta y aprobación -----------------------------------------------------------------------

    [Fact]
    public async Task Create_ByEmail_IsRequestedAndApprovedByAdmin()
    {
        var user = User("Juana", birthDate: new DateOnly(1990, 5, 20));
        GivenUsers(user);
        var planId = Guid.NewGuid();
        var created = Membership(10000, AccountMember(user.Id, isHolder: true));
        memberships.CreateMembership(planId, user.Id, user.BirthDate, AdminId, AdminId, Arg.Any<CancellationToken>()).Returns(created);

        var result = Success(await service.CreateAsync(AdminId, new CreateMembershipRequest("juana@parquesur.test", planId), Ct));

        Assert.Equal(created.Id, result.Id);
    }

    [Fact]
    public async Task Create_UnknownEmail_ReturnsNotFound()
    {
        var result = await service.CreateAsync(AdminId, new CreateMembershipRequest("nadie@parquesur.test", Guid.NewGuid()), Ct);

        AssertFailure(result, OperationErrorType.NotFound, "MemberUserNotFound");
        await memberships.DidNotReceiveWithAnyArgs().CreateMembership(default, default, default, default, default, Ct);
    }

    [Fact]
    public async Task Create_UserAlreadyMember_ReturnsConflict()
    {
        var user = User();
        GivenUsers(user);
        memberships.CreateMembership(Arg.Any<Guid>(), user.Id, Arg.Any<DateOnly>(), AdminId, AdminId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new UserAlreadyMemberException(user.Id));

        var result = await service.CreateAsync(AdminId, new CreateMembershipRequest(user.Email, Guid.NewGuid()), Ct);

        AssertFailure(result, OperationErrorType.Conflict, "UserAlreadyMember");
    }

    [Fact]
    public async Task Approve_UsesHolderBirthDateFromUsers()
    {
        var holder = User(birthDate: new DateOnly(1980, 1, 1));
        GivenUsers(holder);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true, MemberStatus.Pending), Minor());
        var newPlanId = Guid.NewGuid();
        memberships.GetMembership(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);
        memberships.Approve(membership.Id, AdminId, newPlanId, holder.BirthDate, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await service.ApproveAsync(membership.Id, AdminId, new ApproveMembershipRequest(newPlanId), Ct));

        await memberships.Received(1).Approve(membership.Id, AdminId, newPlanId, holder.BirthDate, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Approve_HolderNoLongerExists_ReturnsNotFound()
    {
        var membership = Membership(10000, AccountMember(Guid.NewGuid(), isHolder: true, MemberStatus.Pending));
        memberships.GetMembership(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);

        var result = await service.ApproveAsync(membership.Id, AdminId, new ApproveMembershipRequest(null), Ct);

        AssertFailure(result, OperationErrorType.NotFound, "UserAccountNotFound");
        await memberships.DidNotReceiveWithAnyArgs().Approve(default, default, default, default, Ct);
    }

    // --- Cambio de plan ----------------------------------------------------------------------------

    [Fact]
    public async Task ChangePlan_UsesHolderBirthDateAndNotifiesTheHolder()
    {
        var holder = User(birthDate: new DateOnly(1980, 1, 1));
        GivenUsers(holder);
        var before = Membership(30000, AccountMember(holder.Id, isHolder: true));
        var after = BonifiedPlan(before with { Plan = before.Plan with { Id = Guid.NewGuid() } });
        memberships.GetMembership(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        memberships.ChangePlan(before.Id, after.Plan.Id, holder.BirthDate, Arg.Any<CancellationToken>()).Returns(after);

        var result = Success(await service.ChangePlanAsync(before.Id, AdminId, new ChangePlanRequest(after.Plan.Id), Ct));

        Assert.Equal(("Secretaría", true, 0m), (result.Plan.Name, result.Plan.IsBonified, result.MonthlyTotal));
        var notification = PublishedTo(holder.Id);
        Assert.Equal(NotificationType.MembershipPlanChanged, notification.Type);
        Assert.True(notification.SendEmail);
    }

    [Fact]
    public async Task ChangePlan_SamePlan_DoesNotNotify()
    {
        var holder = User();
        GivenUsers(holder);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true));
        memberships.GetMembership(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);
        memberships.ChangePlan(default, default, default, Ct).ReturnsForAnyArgs(membership);

        Success(await service.ChangePlanAsync(membership.Id, AdminId, new ChangePlanRequest(membership.Plan.Id), Ct));

        Assert.Empty(Published());
    }

    [Fact]
    public async Task ChangePlan_HolderNoLongerExists_ReturnsNotFound()
    {
        var membership = Membership(10000, AccountMember(Guid.NewGuid(), isHolder: true));
        memberships.GetMembership(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);

        var result = await service.ChangePlanAsync(membership.Id, AdminId, new ChangePlanRequest(Guid.NewGuid()), Ct);

        AssertFailure(result, OperationErrorType.NotFound, "UserAccountNotFound");
        await memberships.DidNotReceiveWithAnyArgs().ChangePlan(default, default, default, Ct);
    }

    [Fact]
    public async Task ChangePlan_PlanNotAvailable_ReturnsValidation()
    {
        var holder = User();
        GivenUsers(holder);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true));
        memberships.GetMembership(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);
        memberships.ChangePlan(default, default, default, Ct).ThrowsAsyncForAnyArgs(new PlanNotAvailableException(Guid.NewGuid()));

        var result = await service.ChangePlanAsync(membership.Id, AdminId, new ChangePlanRequest(Guid.NewGuid()), Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal("PlanNotAvailable", result.ErrorCode);
        Assert.Empty(Published());
    }

    // --- Resto de las operaciones: delegan y enriquecen ------------------------------------------

    public static TheoryData<string> DelegatedOperations =>
        ["Reject", "Suspend", "Reactivate", "Cancel", "AddAccount", "AddMinor", "ApproveMember", "RejectMember", "RemoveMember"];

    [Theory]
    [MemberData(nameof(DelegatedOperations))]
    public async Task DelegatedOperation_CallsRepositoryAndEnriches(string operation)
    {
        var holder = User("Juana");
        var other = User("Otra");
        GivenUsers(holder, other);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true));
        var memberId = Guid.NewGuid();
        AddMinorRequest minor = new("Lucía", "Pérez", Today.AddYears(-8), Gender.Female);
        memberships.Reject(default, default, default!, Ct).ReturnsForAnyArgs(membership);
        memberships.Suspend(default, Ct).ReturnsForAnyArgs(membership);
        memberships.Reactivate(default, Ct).ReturnsForAnyArgs(membership);
        memberships.Cancel(default, Ct).ReturnsForAnyArgs(membership);
        memberships.AddMemberWithAccount(default, default, default, Ct).ReturnsForAnyArgs(membership);
        memberships.AddMinor(default, default!, default, Ct).ReturnsForAnyArgs(membership);
        memberships.ApproveMember(default, default, Ct).ReturnsForAnyArgs(membership);
        memberships.RejectMember(default, default, Ct).ReturnsForAnyArgs(membership);
        memberships.RemoveMember(default, default, Ct).ReturnsForAnyArgs(membership);

        var result = operation switch
        {
            "Reject" => await service.RejectAsync(membership.Id, AdminId, new RejectMembershipRequest("Faltan datos"), Ct),
            "Suspend" => await service.SuspendAsync(membership.Id, Ct),
            "Reactivate" => await service.ReactivateAsync(membership.Id, Ct),
            "Cancel" => await service.CancelAsync(membership.Id, Ct),
            "AddAccount" => await service.AddMemberWithAccountAsync(membership.Id, new AddMemberWithAccountRequest(other.Email), Ct),
            "AddMinor" => await service.AddMinorAsync(membership.Id, minor, Ct),
            "ApproveMember" => await service.ApproveMemberAsync(membership.Id, memberId, Ct),
            "RejectMember" => await service.RejectMemberAsync(membership.Id, memberId, Ct),
            "RemoveMember" => await service.RemoveMemberAsync(membership.Id, memberId, Ct),
            _ => throw new ArgumentOutOfRangeException(nameof(operation)),
        };

        Assert.Equal("Juana", Success(result).Members[0].FirstName);
        var ct = Arg.Any<CancellationToken>();
        switch (operation)
        {
            case "Reject": await memberships.Received(1).Reject(membership.Id, AdminId, "Faltan datos", ct); break;
            case "Suspend": await memberships.Received(1).Suspend(membership.Id, ct); break;
            case "Reactivate": await memberships.Received(1).Reactivate(membership.Id, ct); break;
            case "Cancel": await memberships.Received(1).Cancel(membership.Id, ct); break;
            // Lo que da de alta un Admin nace aprobado
            case "AddAccount": await memberships.Received(1).AddMemberWithAccount(membership.Id, other.Id, true, ct); break;
            case "AddMinor": await memberships.Received(1).AddMinor(membership.Id, minor, true, ct); break;
            case "ApproveMember": await memberships.Received(1).ApproveMember(membership.Id, memberId, ct); break;
            case "RejectMember": await memberships.Received(1).RejectMember(membership.Id, memberId, ct); break;
            case "RemoveMember": await memberships.Received(1).RemoveMember(membership.Id, memberId, ct); break;
        }
    }

    // --- Listado ---------------------------------------------------------------------------------

    private static MembershipSummaryDto Summary(Guid holderUserId) =>
        new(Guid.NewGuid(), MembershipStatus.Active, "Grupo familiar", PlanKind.Family, holderUserId, "", "", 1, 0, 0, DateTime.UtcNow);

    [Fact]
    public async Task Search_WithoutText_DoesNotSearchUsersAndCompletesHolders()
    {
        var holder = User("Juana", "Pérez");
        GivenUsers(holder);
        PagedResult<MembershipSummaryDto> page = new([Summary(holder.Id), Summary(Guid.NewGuid())], 2, 1, 20);
        MembershipSearchFilter filter = new(MembershipStatus.Active, PendingMembers: true, Search: "  ");
        memberships.SearchMemberships(filter, Arg.Is<MembershipUserFilter>(u => u.SearchUserIds == null && u.GenderUserIds == null), 1, 20,
            Arg.Any<CancellationToken>()).Returns(page);

        var result = Success(await service.SearchAsync(filter, 1, 20, Ct));

        await directory.DidNotReceiveWithAnyArgs().SearchIds(default!, default, Ct);
        await directory.DidNotReceiveWithAnyArgs().IdsByGender(default, Ct);
        Assert.Equal([("Juana Pérez", holder.Email), ("", "")], result.Items.Select(i => (i.HolderName, i.HolderEmail)));
        Assert.Equal(2, result.Total);
    }

    [Fact]
    public async Task Search_WithText_PassesMatchingUserIds()
    {
        IReadOnlyList<Guid> userIds = [Guid.NewGuid()];
        directory.SearchIds("ana", 200, Arg.Any<CancellationToken>()).Returns(userIds);
        MembershipSearchFilter filter = new(Search: "ana");
        memberships.SearchMemberships(filter, Arg.Any<MembershipUserFilter>(), 2, 10, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<MembershipSummaryDto>([], 0, 2, 10));

        Success(await service.SearchAsync(filter, 2, 10, Ct));

        await memberships.Received(1).SearchMemberships(
            filter, Arg.Is<MembershipUserFilter>(u => u.SearchUserIds == userIds && u.GenderUserIds == null), 2, 10, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Search_WithGender_PassesTheUsersOfThatGender()
    {
        IReadOnlyList<Guid> women = [Guid.NewGuid(), Guid.NewGuid()];
        directory.IdsByGender(Gender.Female, Arg.Any<CancellationToken>()).Returns(women);
        var planId = Guid.NewGuid();
        MembershipSearchFilter filter = new(Gender: Gender.Female, PlanId: planId);
        memberships.SearchMemberships(filter, Arg.Any<MembershipUserFilter>(), 1, 20, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<MembershipSummaryDto>([], 0, 1, 20));

        Success(await service.SearchAsync(filter, 1, 20, Ct));

        await memberships.Received(1).SearchMemberships(
            filter, Arg.Is<MembershipUserFilter>(u => u.GenderUserIds == women && u.SearchUserIds == null), 1, 20, Arg.Any<CancellationToken>());
    }

    // --- Exportación a Excel ---------------------------------------------------------------------

    [Fact]
    public async Task Export_UsesTheFiltersAndCompletesTheAccountsFromUsers()
    {
        var holder = User("Juana", "Pérez") with { PhoneNumber = "+5491123456789" };
        GivenUsers(holder);
        IReadOnlyList<Guid> women = [holder.Id];
        directory.IdsByGender(Gender.Female, Arg.Any<CancellationToken>()).Returns(women);
        MembershipSearchFilter filter = new(MembershipStatus.Active, Gender: Gender.Female);
        MembershipExportRow row = new(
            Guid.NewGuid(), MembershipStatus.Active, "Grupo familiar", PlanKind.Family, false,
            [
                new(holder.Id, 12, true, MemberStatus.Active, "", ""),
                new(null, 13, false, MemberStatus.Active, "Lucía", "Pérez"),
            ],
            2, 0, 0, DateTime.UtcNow);
        memberships.ExportMemberships(filter, Arg.Is<MembershipUserFilter>(u => u.GenderUserIds == women), Members.Application.Services.MembershipsService.MaxExportRows,
            Arg.Any<CancellationToken>()).Returns([row]);

        var result = Success(await service.ExportAsync(filter, Ct));

        var members = Assert.Single(result).Members;
        Assert.Equal(
            [("Juana Pérez", holder.Email, holder.PhoneNumber), ("Lucía Pérez", null, null)],
            members.Select(m => (m.FullName, m.Email, m.PhoneNumber)));
    }

    [Fact]
    public async Task Export_PropagatesUnexpectedExceptions()
    {
        memberships.ExportMemberships(Arg.Any<MembershipSearchFilter>(), Arg.Any<MembershipUserFilter>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("BD caída"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ExportAsync(new MembershipSearchFilter(), Ct));
    }

    // --- Contadores y evolución ------------------------------------------------------------------

    [Fact]
    public async Task GetStats_ReturnsRepositoryCounts()
    {
        MembershipStatsDto stats = new(10, 5, 1, 2, 3, 4);
        memberships.GetStats(Arg.Any<CancellationToken>()).Returns(stats);

        Assert.Equal(stats, Success(await service.GetStatsAsync(Ct)));
    }

    [Theory]
    [InlineData(6, 6)]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(24, 24)]
    [InlineData(50, 24)]
    public async Task GetTrends_ClampsMonthsAndUsesNinetyDayWindow(int requested, int expected)
    {
        TrendsDto trends = new([], null, null, 90);
        memberships.GetTrends(expected, 90, Arg.Any<CancellationToken>()).Returns(trends);

        Assert.Equal(trends, Success(await service.GetTrendsAsync(requested, Ct)));
        await memberships.Received(1).GetTrends(expected, 90, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UnexpectedError_Propagates()
    {
        memberships.GetStats(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("BD caída"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetStatsAsync(Ct));
    }
}
