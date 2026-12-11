using NSubstitute;
using ParqueSur.Members.Application.Services;
using ParqueSur.Members.Contracts.Billing;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.Members.Application.Tests;

/// <summary>El detalle de la cuota para Billing: la misma regla que <c>MonthlyTotal</c>.</summary>
public class MembershipFeesTests : MembersServiceTest
{
    private MembershipFees Fees() => new(memberships, Enricher());

    [Fact]
    public async Task Get_PlanFeeAndOneLinePerActiveEnrollmentWithFee()
    {
        var holder = User("Marta", "Gómez");
        GivenUsers(holder);
        var hockey = CategoryInfo(sportName: "Hockey");
        var basket = CategoryInfo(sportName: "Básquet");
        var chess = CategoryInfo(sportName: "Ajedrez");
        GivenCategories(hockey, basket, chess);
        GivenSports(SportInfo(hockey.SportId, "Hockey", 12000), SportInfo(basket.SportId, "Básquet", 8000), SportInfo(chess.SportId, "Ajedrez", null));
        var membership = Membership(30000,
            AccountMember(holder.Id, isHolder: true, enrollments: Enrollment(basket.SportId, basket.Id)),
            Minor("Lucía", enrollments:
            [
                Enrollment(hockey.SportId, hockey.Id),
                Enrollment(basket.SportId, basket.Id, EnrollmentStatus.Pending),
                Enrollment(chess.SportId, chess.Id),
            ]));
        memberships.GetMembership(membership.Id, Ct).Returns(membership);

        var fees = await Fees().Get(membership.Id, Ct);

        Assert.Equal((membership.Id, MembershipStatus.Active, holder.Id, "Marta Gómez", 50000m),
            (fees.MembershipId, fees.Status, fees.HolderUserId, fees.HolderName, fees.Total));
        Assert.Equal(
            [
                new FeeLineDto(FeeLineKind.Plan, "Cuota social · Grupo familiar", 30000m),
                new FeeLineDto(FeeLineKind.Sport, "Básquet · Marta Gómez", 8000m),
                new FeeLineDto(FeeLineKind.Sport, "Hockey · Lucía Pérez", 12000m),
            ],
            fees.Lines);
        // El total es el mismo que ve el socio en su afiliación
        Assert.Equal((await Enricher().Enrich(membership, Ct)).MonthlyTotal, fees.Total);
    }

    /// <summary>Lo bonificado queda en $0 (el socio ve el beneficio) y el total es lo que se cobra.</summary>
    [Fact]
    public async Task Get_BonifiedPlanAndEnrollment_LinesInZeroWithSuffix()
    {
        var holder = User("Marta", "Gómez");
        GivenUsers(holder);
        var hockey = CategoryInfo(sportName: "Hockey");
        var basket = CategoryInfo(sportName: "Básquet");
        GivenCategories(hockey, basket);
        GivenSports(SportInfo(hockey.SportId, "Hockey", 5000), SportInfo(basket.SportId, "Básquet", 8000));
        var membership = BonifiedPlan(Membership(30000,
            AccountMember(holder.Id, isHolder: true, enrollments: [Enrollment(hockey.SportId, hockey.Id), Bonified(Enrollment(basket.SportId, basket.Id))])));
        memberships.GetMembership(membership.Id, Ct).Returns(membership);

        var fees = await Fees().Get(membership.Id, Ct);

        Assert.Equal(
            [
                new FeeLineDto(FeeLineKind.Plan, "Cuota social · Secretaría (bonificada)", 0m),
                new FeeLineDto(FeeLineKind.Sport, "Hockey · Marta Gómez", 5000m),
                new FeeLineDto(FeeLineKind.Sport, "Básquet · Marta Gómez (bonificado)", 0m),
            ],
            fees.Lines);
        Assert.Equal(5000m, fees.Total);
        Assert.Equal(fees.Lines.Sum(l => l.Amount), fees.Total);
    }

    [Fact]
    public async Task Get_PlanWithoutFee_NoPlanLine()
    {
        var holder = User();
        GivenUsers(holder);
        var membership = Membership(null, AccountMember(holder.Id, isHolder: true));
        memberships.GetMembership(membership.Id, Ct).Returns(membership);

        var fees = await Fees().Get(membership.Id, Ct);

        Assert.Empty(fees.Lines);
        Assert.Equal(0m, fees.Total);
    }

    [Fact]
    public async Task GetActive_OnePerActiveMembership()
    {
        var first = Membership(10000, AccountMember(Guid.NewGuid(), isHolder: true));
        var second = Membership(20000, AccountMember(Guid.NewGuid(), isHolder: true));
        memberships.GetActiveMembershipIds(Ct).Returns([first.Id, second.Id]);
        memberships.GetMembership(first.Id, Ct).Returns(first);
        memberships.GetMembership(second.Id, Ct).Returns(second);

        var fees = await Fees().GetActive(Ct);

        Assert.Equal([(first.Id, 10000m), (second.Id, 20000m)], fees.Select(f => (f.MembershipId, f.Total)));
    }

    [Fact]
    public async Task GetMembershipOfUser_SaysIfHeIsTheHolder()
    {
        var holder = Guid.NewGuid();
        var member = Guid.NewGuid();
        var membership = Membership(10000, AccountMember(holder, isHolder: true), AccountMember(member));
        memberships.GetCurrentMembershipOfUser(holder, Ct).Returns(membership);
        memberships.GetCurrentMembershipOfUser(member, Ct).Returns(membership);

        Assert.Equal(new UserMembershipDto(membership.Id, MembershipStatus.Active, true), await Fees().GetMembershipOfUser(holder, Ct));
        Assert.Equal(new UserMembershipDto(membership.Id, MembershipStatus.Active, false), await Fees().GetMembershipOfUser(member, Ct));
        Assert.Null(await Fees().GetMembershipOfUser(Guid.NewGuid(), Ct));
    }
}
