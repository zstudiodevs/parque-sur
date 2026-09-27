using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Application.Tests;

/// <summary>Autogestión de la afiliación: solo el titular gestiona el grupo.</summary>
public class MembershipsSelfServiceTests : MembersServiceTest
{
    private readonly IMembershipsService service;

    public MembershipsSelfServiceTests()
    {
        service = MembershipsService();
    }

    /// <summary>Afiliación de <paramref name="holder"/> y <paramref name="others"/>: es la actual de cada socio con cuenta.</summary>
    private MembershipDto GivenMembershipOf(MemberDto holder, params MemberDto[] others)
    {
        var membership = Membership(10000, [holder, .. others]);
        foreach (var userId in membership.Members.Where(m => m.UserId is not null).Select(m => m.UserId!.Value))
            memberships.GetCurrentMembershipOfUser(userId, Arg.Any<CancellationToken>()).Returns(membership);
        return membership;
    }

    // --- Consulta y solicitud --------------------------------------------------------------------

    [Fact]
    public async Task GetMyMembership_ReturnsItEnriched()
    {
        var user = User("Juana");
        GivenUsers(user);
        GivenMembershipOf(AccountMember(user.Id, isHolder: true));

        var membership = Success(await service.GetMyMembershipAsync(user.Id, Ct));

        Assert.Equal("Juana", membership.Members[0].FirstName);
    }

    [Fact]
    public async Task GetMyMembership_WithoutAny_ReturnsNotFound() =>
        AssertFailure(await service.GetMyMembershipAsync(Guid.NewGuid(), Ct), OperationErrorType.NotFound, "NoMembership");

    [Fact]
    public async Task RequestMembership_UsesBirthDateFromUsers()
    {
        var user = User(birthDate: new DateOnly(1990, 5, 20));
        GivenUsers(user);
        var planId = Guid.NewGuid();
        var created = Membership(10000, AccountMember(user.Id, isHolder: true, MemberStatus.Pending));
        memberships.CreateMembership(planId, user.Id, user.BirthDate, user.Id, null, Arg.Any<CancellationToken>()).Returns(created);

        var result = Success(await service.RequestMembershipAsync(user.Id, new RequestMembershipRequest(planId), Ct));

        Assert.Equal(created.Id, result.Id);
    }

    [Fact]
    public async Task RequestMembership_UnknownUser_ReturnsNotFoundWithoutCallingRepository()
    {
        var result = await service.RequestMembershipAsync(Guid.NewGuid(), new RequestMembershipRequest(Guid.NewGuid()), Ct);

        AssertFailure(result, OperationErrorType.NotFound, "UserAccountNotFound");
        await memberships.DidNotReceiveWithAnyArgs().CreateMembership(default, default, default, default, default, Ct);
    }

    // --- Gestión del grupo (solo el titular) -----------------------------------------------------

    [Fact]
    public async Task Withdraw_ByHolder_Withdraws()
    {
        var holderId = Guid.NewGuid();
        var membership = GivenMembershipOf(AccountMember(holderId, isHolder: true));
        memberships.Withdraw(membership.Id, Arg.Any<CancellationToken>()).Returns(membership with { Status = MembershipStatus.Withdrawn });

        Assert.Equal(MembershipStatus.Withdrawn, Success(await service.WithdrawMyMembershipAsync(holderId, Ct)).Status);
    }

    public static TheoryData<string> HolderOnlyOperations => ["Withdraw", "AddAccount", "AddMinor", "Remove"];

    private Task<OperationResult<MembershipDto>> RunHolderOnly(string operation, Guid userId) => operation switch
    {
        "Withdraw" => service.WithdrawMyMembershipAsync(userId, Ct),
        "AddAccount" => service.AddMyMemberWithAccountAsync(userId, new AddMemberWithAccountRequest("otra@parquesur.test"), Ct),
        "AddMinor" => service.AddMyMinorAsync(userId, new AddMinorRequest("Lucía", "Pérez", Today.AddYears(-8), Gender.Female), Ct),
        "Remove" => service.RemoveMyMemberAsync(userId, Guid.NewGuid(), Ct),
        _ => throw new ArgumentOutOfRangeException(nameof(operation)),
    };

    [Theory]
    [MemberData(nameof(HolderOnlyOperations))]
    public async Task HolderOnlyOperation_ByOtherMember_ReturnsForbidden(string operation)
    {
        var memberUserId = Guid.NewGuid();
        GivenUsers(User("Otra"));
        GivenMembershipOf(AccountMember(Guid.NewGuid(), isHolder: true), AccountMember(memberUserId));

        AssertFailure(await RunHolderOnly(operation, memberUserId), OperationErrorType.Forbidden, "NotMembershipHolder");
        Assert.DoesNotContain(memberships.ReceivedCalls(), c => c.GetMethodInfo().Name != nameof(memberships.GetCurrentMembershipOfUser));
    }

    [Theory]
    [MemberData(nameof(HolderOnlyOperations))]
    public async Task HolderOnlyOperation_WithoutMembership_ReturnsNotFound(string operation) =>
        AssertFailure(await RunHolderOnly(operation, Guid.NewGuid()), OperationErrorType.NotFound, "NoMembership");

    [Fact]
    public async Task AddMyMemberWithAccount_FindsUserByEmail()
    {
        var holderId = Guid.NewGuid();
        var other = User("Otra");
        GivenUsers(other);
        var membership = GivenMembershipOf(AccountMember(holderId, isHolder: true));
        memberships.AddMemberWithAccount(membership.Id, other.Id, false, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await service.AddMyMemberWithAccountAsync(holderId, new AddMemberWithAccountRequest("OTRA@parquesur.test"), Ct));

        await memberships.Received(1).AddMemberWithAccount(membership.Id, other.Id, false, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMyMemberWithAccount_UnknownEmail_ReturnsNotFound()
    {
        var holderId = Guid.NewGuid();
        GivenMembershipOf(AccountMember(holderId, isHolder: true));

        var result = await service.AddMyMemberWithAccountAsync(holderId, new AddMemberWithAccountRequest("nadie@parquesur.test"), Ct);

        AssertFailure(result, OperationErrorType.NotFound, "MemberUserNotFound");
        await memberships.DidNotReceiveWithAnyArgs().AddMemberWithAccount(default, default, default, Ct);
    }

    [Fact]
    public async Task AddMyMinor_AddsAsNotApprovedByAdmin()
    {
        var holderId = Guid.NewGuid();
        var membership = GivenMembershipOf(AccountMember(holderId, isHolder: true));
        AddMinorRequest request = new("Lucía", "Pérez", Today.AddYears(-8), Gender.Female);
        memberships.AddMinor(membership.Id, request, false, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await service.AddMyMinorAsync(holderId, request, Ct));

        await memberships.Received(1).AddMinor(membership.Id, request, false, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMyMinor_DomainRuleViolated_ReturnsValidationWithCode()
    {
        var holderId = Guid.NewGuid();
        var membership = GivenMembershipOf(AccountMember(holderId, isHolder: true));
        memberships.AddMinor(membership.Id, Arg.Any<AddMinorRequest>(), false, Arg.Any<CancellationToken>())
            .ThrowsAsync(new MinorRequiresFamilyPlanException(PlanKind.Individual));

        var result = await service.AddMyMinorAsync(holderId, new AddMinorRequest("Lucía", "Pérez", Today.AddYears(-8), Gender.Female), Ct);

        AssertFailure(result, OperationErrorType.Validation, "MinorRequiresFamilyPlan");
    }

    [Fact]
    public async Task RemoveMyMember_RemovesFromOwnMembership()
    {
        var holderId = Guid.NewGuid();
        var minor = Minor();
        var membership = GivenMembershipOf(AccountMember(holderId, isHolder: true), minor);
        memberships.RemoveMember(membership.Id, minor.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await service.RemoveMyMemberAsync(holderId, minor.Id, Ct));

        await memberships.Received(1).RemoveMember(membership.Id, minor.Id, Arg.Any<CancellationToken>());
    }
}
