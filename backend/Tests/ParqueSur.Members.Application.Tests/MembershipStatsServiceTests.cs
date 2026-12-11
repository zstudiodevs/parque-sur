using NSubstitute;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Shared.Enums;
using ParqueSur.Sports.Contracts;

namespace ParqueSur.Members.Application.Tests;

/// <summary>Cálculos del panel de administración sobre los datos que entrega el repositorio.</summary>
public class MembershipStatsServiceTests : MembersServiceTest
{
    private readonly IMembershipsService service;

    public MembershipStatsServiceTests()
    {
        service = MembershipsService();
    }

    // --- Ingresos --------------------------------------------------------------------------------

    [Fact]
    public async Task GetRevenue_PricesSportsAndOrdersBySubtotal()
    {
        var hockey = Guid.NewGuid();
        var football = Guid.NewGuid();
        var unknown = Guid.NewGuid();
        GivenSports(SportInfo(hockey, "Hockey", 1500), SportInfo(football, "Fútbol", null));
        RevenueLineDto family = new(Guid.NewGuid(), "Grupo familiar", 1, 10000, 10000);
        RevenueLineDto individual = new(Guid.NewGuid(), "Individual", 1, 6000, 6000);
        RevenueLineDto bonus = new(Guid.NewGuid(), "Bonificado", 1, null, 0);
        memberships.GetRevenueCounts(Arg.Any<CancellationToken>()).Returns(new RevenueCountsDto(
            [bonus, individual, family],
            [new SportCountDto(football, 2), new SportCountDto(hockey, 3), new SportCountDto(unknown, 1)]));

        var revenue = Success(await service.GetRevenueAsync(Ct));

        Assert.Equal([family, individual, bonus], revenue.ByPlan);
        Assert.Equal(
            [
                new RevenueLineDto(hockey, "Hockey", 3, 1500, 4500),
                // Sin arancel suman 0; entre iguales, por nombre (el deporte que ya no existe queda sin nombre)
                new RevenueLineDto(unknown, "", 1, null, 0),
                new RevenueLineDto(football, "Fútbol", 2, null, 0),
            ],
            revenue.BySport);
        Assert.Equal((16000m, 4500m, 20500m), (revenue.PlanFees, revenue.SportFees, revenue.Total));
    }

    [Fact]
    public async Task GetRevenue_BonifiedEnrollments_DoNotAdd()
    {
        var hockey = Guid.NewGuid();
        GivenSports(SportInfo(hockey, "Hockey", 5000));
        // Las afiliaciones de un plan bonificado ya vienen con subtotal 0 del repositorio
        RevenueLineDto staff = new(Guid.NewGuid(), "Secretaría", 2, 30000, 0, Bonified: 2);
        memberships.GetRevenueCounts(Arg.Any<CancellationToken>()).Returns(new RevenueCountsDto(
            [staff], [new SportCountDto(hockey, 3, Bonified: 1)]));

        var revenue = Success(await service.GetRevenueAsync(Ct));

        Assert.Equal([new RevenueLineDto(hockey, "Hockey", 3, 5000, 10000, Bonified: 1)], revenue.BySport);
        Assert.Equal((0m, 10000m, 10000m), (revenue.PlanFees, revenue.SportFees, revenue.Total));
    }

    // --- Composición -----------------------------------------------------------------------------

    [Fact]
    public async Task GetComposition_CountsByGenderAndRealAgeRange()
    {
        var adult = User("Juana", birthDate: Today.AddYears(-40), gender: Gender.Female);
        var teen = User("Tomás", birthDate: Today.AddYears(-16), gender: Gender.Male);
        var turning18Tomorrow = User("Ana", birthDate: Today.AddYears(-18).AddDays(1), gender: Gender.Female);
        GivenUsers(adult, teen, turning18Tomorrow);
        PlanCompositionDto byPlan = new(Guid.NewGuid(), "Grupo familiar", PlanKind.Family, 1, 5);
        memberships.GetCompositionData(Arg.Any<CancellationToken>()).Returns(new CompositionDataDto(
            [byPlan],
            [
                new ActiveMemberDataDto(adult.Id, null, null),
                new ActiveMemberDataDto(teen.Id, null, null),
                new ActiveMemberDataDto(turning18Tomorrow.Id, null, null),
                new ActiveMemberDataDto(Guid.NewGuid(), null, null), // su usuario ya no existe
                new ActiveMemberDataDto(null, Today.AddYears(-8), Gender.Female), // menor sin cuenta
            ]));

        var composition = Success(await service.GetCompositionAsync(Ct));

        Assert.Equal((5, 1), (composition.ActiveMembers, composition.MinorsWithoutAccount));
        Assert.Equal([byPlan], composition.ByPlan);
        Assert.Equal(
            [new CountByKeyDto("Female", 3), new CountByKeyDto("Male", 1), new CountByKeyDto("Unknown", 1)],
            composition.ByGender);
        Assert.Equal(
            [
                new CountByKeyDto("0-10", 1), new CountByKeyDto("11-14", 0), new CountByKeyDto("15-17", 2),
                new CountByKeyDto("18-29", 0), new CountByKeyDto("30-49", 1), new CountByKeyDto("50+", 0),
                new CountByKeyDto("Unknown", 1),
            ],
            composition.ByAgeRange);
    }

    [Fact]
    public async Task GetComposition_WithoutMissingData_HasNoUnknownKeys()
    {
        memberships.GetCompositionData(Arg.Any<CancellationToken>()).Returns(new CompositionDataDto(
            [], [new ActiveMemberDataDto(null, Today.AddYears(-60), Gender.Male)]));

        var composition = Success(await service.GetCompositionAsync(Ct));

        Assert.DoesNotContain(composition.ByGender, c => c.Key == "Unknown");
        Assert.DoesNotContain(composition.ByAgeRange, c => c.Key == "Unknown");
        Assert.Equal(1, composition.ByAgeRange.Single(c => c.Key == "50+").Count);
    }

    [Fact]
    public async Task GetComposition_Empty_ReturnsZeroCounts()
    {
        memberships.GetCompositionData(Arg.Any<CancellationToken>()).Returns(new CompositionDataDto([], []));

        var composition = Success(await service.GetCompositionAsync(Ct));

        Assert.Equal(0, composition.ActiveMembers);
        Assert.All(composition.ByGender.Concat(composition.ByAgeRange), c => Assert.Equal(0, c.Count));
        Assert.Equal(6, composition.ByAgeRange.Count);
    }

    // --- Avisos ----------------------------------------------------------------------------------

    private void GivenAlertsData(IReadOnlyList<MinorAlertDataDto> minors, IReadOnlyList<EnrollmentAlertDataDto> enrollments) =>
        memberships.GetAlertsData(Arg.Any<DateOnly>(), Arg.Any<CancellationToken>()).Returns(new AlertsDataDto(minors, enrollments));

    [Fact]
    public async Task GetAlerts_AsksForMinorsTurningFifteenWithinNinetyDays()
    {
        GivenAlertsData([], []);

        Success(await service.GetAlertsAsync(Ct));

        await memberships.Received(1).GetAlertsData(Today.AddDays(90).AddYears(-15), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAlerts_TurningFifteen_WithHolderAndSoonestFirst()
    {
        var holder = User("Juana", "Pérez");
        GivenUsers(holder);
        var later = Today.AddYears(-15).AddDays(60);
        var sooner = Today.AddYears(-15).AddDays(10);
        MinorAlertDataDto laterMinor = new(Guid.NewGuid(), Guid.NewGuid(), "Sofía", "Gómez", later, holder.Id);
        MinorAlertDataDto soonerMinor = new(Guid.NewGuid(), Guid.NewGuid(), "Lucía", "Pérez", sooner, null);
        GivenAlertsData([laterMinor, soonerMinor], []);

        var alerts = Success(await service.GetAlertsAsync(Ct));

        Assert.Equal(
            [
                new TurningFifteenAlertDto(soonerMinor.MemberId, soonerMinor.MembershipId, "Lucía", "Pérez", sooner.AddYears(15), null, null),
                new TurningFifteenAlertDto(laterMinor.MemberId, laterMinor.MembershipId, "Sofía", "Gómez", later.AddYears(15), "Juana Pérez", holder.Email),
            ],
            alerts.TurningFifteen);
        Assert.Equal(2, alerts.TurningFifteenTotal);
    }

    [Fact]
    public async Task GetAlerts_CategoryMismatches_UseNextYearSportAge()
    {
        var nextYear = Today.Year + 1;
        var sub14 = CategoryInfo(sportName: "Hockey", name: "Sub 14", minAge: 13, maxAge: 14);
        var mixed = CategoryInfo(sportName: "Fútbol", name: "Mixta", gender: CategoryGender.Mixed, maxAge: 10);
        GivenCategories(sub14, mixed);
        // Cumple 15 el año que viene: se pasa de Sub 14
        var outgrown = User("Tomás", "Álvarez", new DateOnly(nextYear - 15, 12, 31));
        GivenUsers(outgrown);
        EnrollmentAlertDataDto Alert(Guid? userId, string? firstName, DateOnly? birthDate, Guid categoryId) =>
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), userId, firstName, firstName is null ? null : "Pérez", birthDate, categoryId);
        var outgrownAlert = Alert(outgrown.Id, null, null, sub14.Id);
        var stillFits = Alert(null, "Lucía", new DateOnly(nextYear - 14, 1, 1), sub14.Id);
        var minorOutgrown = Alert(null, "Mateo", new DateOnly(nextYear - 11, 6, 1), mixed.Id);
        var unknownCategory = Alert(null, "Sofía", new DateOnly(nextYear - 30, 1, 1), Guid.NewGuid());
        var unknownUser = Alert(Guid.NewGuid(), null, null, sub14.Id);
        GivenAlertsData([], [outgrownAlert, stillFits, minorOutgrown, unknownCategory, unknownUser]);

        var alerts = Success(await service.GetAlertsAsync(Ct));

        Assert.Equal(nextYear, alerts.CategoryYear);
        Assert.Equal(
            [
                new CategoryAgeAlertDto(minorOutgrown.EnrollmentId, minorOutgrown.MembershipId, minorOutgrown.MemberId, "Mateo", "Pérez", "Fútbol", "Mixta", null, 10, 11),
                new CategoryAgeAlertDto(outgrownAlert.EnrollmentId, outgrownAlert.MembershipId, outgrownAlert.MemberId, "Tomás", "Álvarez", "Hockey", "Sub 14", 13, 14, 15),
            ],
            alerts.CategoryMismatches);
        Assert.Equal(2, alerts.CategoryMismatchTotal);
        Assert.Equal(15, SportAge.For(outgrown.BirthDate, nextYear));
    }

    [Fact]
    public async Task GetAlerts_ListsAreLimitedToTwentyWithTotals()
    {
        var category = CategoryInfo(maxAge: 10);
        GivenCategories(category);
        var minors = Enumerable.Range(0, 25)
            .Select(i => new MinorAlertDataDto(Guid.NewGuid(), Guid.NewGuid(), $"Menor {i}", "Pérez", Today.AddYears(-15).AddDays(i), null))
            .ToList();
        var enrollments = Enumerable.Range(0, 22)
            .Select(i => new EnrollmentAlertDataDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, $"Menor {i}", "Pérez", Today.AddYears(-14), category.Id))
            .ToList();
        GivenAlertsData(minors, enrollments);

        var alerts = Success(await service.GetAlertsAsync(Ct));

        Assert.Equal((20, 25), (alerts.TurningFifteen.Count, alerts.TurningFifteenTotal));
        Assert.Equal((20, 22), (alerts.CategoryMismatches.Count, alerts.CategoryMismatchTotal));
        Assert.Equal("Menor 0", alerts.TurningFifteen[0].FirstName);
    }
}
