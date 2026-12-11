using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Consultas del panel de administración, sobre un conjunto de datos conocido en una base limpia.</summary>
public class MembershipStatsTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    private record Dataset(
        PlanDto Family, PlanDto Individual, PlanDto Bonus, MembershipDto FamilyActive, Guid HolderUserId, Guid AdultUserId,
        Guid HockeySportId, Guid FootballSportId);

    /// <summary>
    /// - Familiar activa: titular y adulto activos, un socio pendiente, la menor "Lucía" (8 años) y la menor "Sofía"
    ///   (cumple 15 en 30 días). Inscripciones: adulto en hockey (activa), Lucía en fútbol (activa), titular en hockey
    ///   (pendiente).
    /// - Individual activa; individual suspendida (con una inscripción activa en fútbol); familiar pendiente;
    ///   individual cancelada; bonificada (sin cuota) activa.
    /// </summary>
    private async Task<Dataset> CreateDataset()
    {
        var family = await CreatePlan("Grupo familiar", PlanKind.Family, fee: 10000);
        await Plans(r => r.AddFee(family.Id, new AddPlanFeeRequest(12000, Today.AddMonths(1)), CancellationToken.None));
        var individual = await CreatePlan("Individual", PlanKind.Individual, fee: 6000);
        var bonus = await CreatePlan("Bonificado", PlanKind.Individual, isPublic: false, fee: null);
        var hockey = Guid.NewGuid();
        var football = Guid.NewGuid();

        var holderUserId = Guid.NewGuid();
        var adultUserId = Guid.NewGuid();
        var familyActive = await CreateApproved(family.Id, holderUserId);
        var withAdult = await AddAccountMember(familyActive.Id, adultUserId, byAdmin: true);
        await AddAccountMember(familyActive.Id, Guid.NewGuid(), byAdmin: false);
        var withLucia = await AddMinor(familyActive.Id, "Lucía", birthDate: Today.AddYears(-8));
        await AddMinor(familyActive.Id, "Sofía", birthDate: Today.AddYears(-15).AddDays(30));
        await Enroll(familyActive.Id, Member(withAdult, adultUserId).Id, Category(hockey));
        await Enroll(familyActive.Id, Minor(withLucia, "Lucía").Id, Category(football));
        await Enroll(familyActive.Id, familyActive.Members[0].Id, Category(hockey), byAdmin: false);

        await CreateApproved(individual.Id);
        var suspended = await CreateApproved(individual.Id);
        await Enroll(suspended.Id, suspended.Members[0].Id, Category(football));
        await Memberships(r => r.Suspend(suspended.Id, CancellationToken.None));
        await Request(family.Id);
        var cancelled = await CreateApproved(individual.Id);
        await Memberships(r => r.Cancel(cancelled.Id, CancellationToken.None));
        await CreateApproved(bonus.Id);

        return new Dataset(family, individual, bonus, await Get(familyActive.Id), holderUserId, adultUserId, hockey, football);
    }

    // --- Contadores ------------------------------------------------------------------------------

    [Fact]
    public async Task GetStats_EmptyDatabase_AllZero() =>
        Assert.Equal(new MembershipStatsDto(0, 0, 0, 0, 0, 0), await Memberships(r => r.GetStats(CancellationToken.None)));

    [Fact]
    public async Task GetStats_CountsEachFigure()
    {
        await CreateDataset();

        var stats = await Memberships(r => r.GetStats(CancellationToken.None));

        Assert.Equal(
            new MembershipStatsDto(
                ActiveMembers: 6, // familiar: titular, adulto, Lucía, Sofía; individual; bonificada (la suspendida no cuenta)
                ActiveMemberships: 3,
                SuspendedMemberships: 1,
                PendingMemberships: 1,
                PendingMembers: 1,
                PendingEnrollments: 1),
            stats);
    }

    // --- Ingresos --------------------------------------------------------------------------------

    [Fact]
    public async Task GetRevenueCounts_ActiveMembershipsWithCurrentFees()
    {
        var data = await CreateDataset();

        var revenue = await Memberships(r => r.GetRevenueCounts(CancellationToken.None));

        Assert.Equal(
            [
                new RevenueLineDto(data.Bonus.Id, "Bonificado", 1, null, 0),
                new RevenueLineDto(data.Family.Id, "Grupo familiar", 1, 10000, 10000),
                new RevenueLineDto(data.Individual.Id, "Individual", 1, 6000, 6000),
            ],
            revenue.ByPlan.OrderBy(p => p.Name));
        // Solo las inscripciones activas de afiliaciones activas (ni la pendiente ni la de la suspendida)
        Assert.Equal(
            [new SportCountDto(data.HockeySportId, 1), new SportCountDto(data.FootballSportId, 1)],
            revenue.ActiveEnrollmentsBySport.OrderBy(s => s.SportId == data.FootballSportId));
    }

    [Fact]
    public async Task GetRevenueCounts_BonifiedPlansAndEnrollmentsDoNotAdd()
    {
        var family = await CreatePlan("Grupo familiar", PlanKind.Family, fee: 10000);
        var staff = await CreatePlan("Secretaría", PlanKind.Individual, isPublic: false, fee: 30000, isBonified: true);
        await CreateApproved(staff.Id);
        await CreateApproved(staff.Id);
        var hockey = Guid.NewGuid();
        var membership = await CreateApproved(family.Id);
        var withMinor = await AddMinor(membership.Id, "Lucía");
        await Enroll(membership.Id, membership.Members[0].Id, Category(hockey));
        var minorEnrollment = LastEnrollment(await Enroll(membership.Id, Minor(withMinor, "Lucía").Id, Category(hockey)), Minor(withMinor, "Lucía").Id);
        await Memberships(r => r.BonifyEnrollment(membership.Id, minorEnrollment.Id, AdminId, CancellationToken.None));

        var revenue = await Memberships(r => r.GetRevenueCounts(CancellationToken.None));

        Assert.Equal(
            [
                new RevenueLineDto(family.Id, "Grupo familiar", 1, 10000, 10000),
                new RevenueLineDto(staff.Id, "Secretaría", 2, 30000, 0, Bonified: 2),
            ],
            revenue.ByPlan.OrderBy(p => p.Name));
        Assert.Equal([new SportCountDto(hockey, 2, Bonified: 1)], revenue.ActiveEnrollmentsBySport);
    }

    // --- Composición -----------------------------------------------------------------------------

    [Fact]
    public async Task GetCompositionData_ByPlanMostMembersFirst()
    {
        var data = await CreateDataset();

        var composition = await Memberships(r => r.GetCompositionData(CancellationToken.None));

        Assert.Equal(
            [
                new PlanCompositionDto(data.Family.Id, "Grupo familiar", PlanKind.Family, 1, 4),
                new PlanCompositionDto(data.Bonus.Id, "Bonificado", PlanKind.Individual, 1, 1),
                new PlanCompositionDto(data.Individual.Id, "Individual", PlanKind.Individual, 1, 1),
            ],
            composition.ByPlan);
    }

    [Fact]
    public async Task GetCompositionData_ReturnsEachActiveMemberOwnData()
    {
        var data = await CreateDataset();

        var composition = await Memberships(r => r.GetCompositionData(CancellationToken.None));

        Assert.Equal(6, composition.Members.Count);
        Assert.Contains(new ActiveMemberDataDto(data.AdultUserId, null, null), composition.Members);
        Assert.Contains(new ActiveMemberDataDto(null, Today.AddYears(-8), Gender.Female), composition.Members);
        Assert.Equal(2, composition.Members.Count(m => m.UserId is null));
    }

    // --- Avisos ----------------------------------------------------------------------------------

    [Fact]
    public async Task GetAlertsData_MinorsBornUpToLimitWithTheirHolder()
    {
        var data = await CreateDataset();

        var alerts = await Memberships(r => r.GetAlertsData(Today.AddYears(-15).AddDays(90), CancellationToken.None));

        var sofia = Minor(data.FamilyActive, "Sofía");
        Assert.Equal(
            new MinorAlertDataDto(sofia.Id, data.FamilyActive.Id, "Sofía", "Pérez", sofia.BirthDate, data.HolderUserId),
            Assert.Single(alerts.Minors));
    }

    [Fact]
    public async Task GetAlertsData_ActiveEnrollmentsOfActiveMembers()
    {
        var data = await CreateDataset();

        var alerts = await Memberships(r => r.GetAlertsData(Today.AddYears(-20), CancellationToken.None));

        Assert.Empty(alerts.Minors);
        var lucia = Minor(data.FamilyActive, "Lucía");
        var adult = Member(data.FamilyActive, data.AdultUserId);
        Assert.Equal(2, alerts.ActiveEnrollments.Count);
        Assert.Contains(
            new EnrollmentAlertDataDto(lucia.Enrollments[0].Id, data.FamilyActive.Id, lucia.Id, null, "Lucía", "Pérez", lucia.BirthDate, lucia.Enrollments[0].CategoryId),
            alerts.ActiveEnrollments);
        Assert.Contains(
            new EnrollmentAlertDataDto(adult.Enrollments[0].Id, data.FamilyActive.Id, adult.Id, data.AdultUserId, null, null, null, adult.Enrollments[0].CategoryId),
            alerts.ActiveEnrollments);
    }

    // --- Evolución -------------------------------------------------------------------------------

    private static string MonthKey(DateTime date) => date.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    [Fact]
    public async Task GetTrends_EmptyDatabase_ZeroMonthsAndNoAverages()
    {
        var trends = await Memberships(r => r.GetTrends(3, 90, CancellationToken.None));

        var now = Fixture.Clock.UtcNow;
        Assert.Equal(
            [MonthKey(now.AddMonths(-2)), MonthKey(now.AddMonths(-1)), MonthKey(now)],
            trends.Months.Select(m => m.Month));
        Assert.All(trends.Months, m => Assert.Equal(new MonthTrendDto(m.Month, 0, 0, 0, 0), m));
        Assert.Null(trends.AverageMembershipApprovalHours);
        Assert.Null(trends.AverageEnrollmentApprovalHours);
        Assert.Equal(90, trends.ApprovalWindowDays);
    }

    [Fact]
    public async Task GetTrends_CountsByMonthAndAveragesMemberRequests()
    {
        var now = Fixture.Clock.UtcNow;
        var thisMonth = new DateTime(now.Year, now.Month, 1, 12, 0, 0, DateTimeKind.Utc);
        var twoMonthsAgo = thisMonth.AddMonths(-2);
        var lastMonth = thisMonth.AddMonths(-1);
        var plan = await CreatePlan();

        // Alta en ventanilla hace dos meses (no cuenta en el promedio: la pidió y aprobó el Admin), con un socio
        // que entró y se fue el mes pasado, y una inscripción dada de alta por el Admin hoy
        var byAdmin = await CreateApproved(plan.Id);
        var leaverUserId = Guid.NewGuid();
        var leaverId = Member(await AddAccountMember(byAdmin.Id, leaverUserId, byAdmin: true), leaverUserId).Id;
        await Memberships(r => r.RemoveMember(byAdmin.Id, leaverId, CancellationToken.None));
        await Enroll(byAdmin.Id, byAdmin.Members[0].Id);
        await Db(db => db.Memberships.Where(m => m.Id == byAdmin.Id).ExecuteUpdateAsync(s => s
            .SetProperty(m => m.RequestedAt, twoMonthsAgo)
            .SetProperty(m => m.ReviewedAt, twoMonthsAgo)));
        await Db(db => db.Members.Where(m => m.Id == byAdmin.Members[0].Id).ExecuteUpdateAsync(s => s
            .SetProperty(m => m.ApprovedAt, twoMonthsAgo)));
        await Db(db => db.Members.Where(m => m.Id == leaverId).ExecuteUpdateAsync(s => s
            .SetProperty(m => m.ApprovedAt, lastMonth)
            .SetProperty(m => m.RemovedAt, lastMonth.AddDays(5))));

        // Solicitud de un socio aprobada tras 10 horas, con una inscripción pedida por el socio aprobada tras 4 horas
        var requested = await Request(plan.Id);
        await Approve(requested.Id);
        var enrollment = LastEnrollment(await Enroll(requested.Id, requested.Members[0].Id, byAdmin: false), requested.Members[0].Id);
        await Memberships(r => r.ApproveEnrollment(requested.Id, enrollment.Id, AdminId, CancellationToken.None));
        await Db(db => db.Memberships.Where(m => m.Id == requested.Id).ExecuteUpdateAsync(s => s
            .SetProperty(m => m.RequestedAt, m => m.ReviewedAt!.Value.AddHours(-10))));
        await Db(db => db.Enrollments.Where(e => e.Id == enrollment.Id).ExecuteUpdateAsync(s => s
            .SetProperty(e => e.RequestedAt, e => e.ReviewedAt!.Value.AddHours(-4))));

        // No suman: una solicitud retirada (nunca fue socio) y una rechazada
        var withdrawn = await Request(plan.Id);
        await Memberships(r => r.Withdraw(withdrawn.Id, CancellationToken.None));
        var rejected = await Request(plan.Id);
        await Memberships(r => r.Reject(rejected.Id, AdminId, "No", CancellationToken.None));

        var trends = await Memberships(r => r.GetTrends(3, 90, CancellationToken.None));

        Assert.Equal(
            [
                new MonthTrendDto(MonthKey(twoMonthsAgo), NewMembers: 1, LeftMembers: 0, NewMemberships: 1, NewEnrollments: 0),
                new MonthTrendDto(MonthKey(lastMonth), NewMembers: 1, LeftMembers: 1, NewMemberships: 0, NewEnrollments: 0),
                new MonthTrendDto(MonthKey(thisMonth), NewMembers: 1, LeftMembers: 0, NewMemberships: 1, NewEnrollments: 2),
            ],
            trends.Months);
        Assert.Equal(10.0, trends.AverageMembershipApprovalHours);
        Assert.Equal(4.0, trends.AverageEnrollmentApprovalHours);
    }

    [Fact]
    public async Task GetTrends_ApprovalsOutsideWindow_AreNotAveraged()
    {
        var plan = await CreatePlan();
        var requested = await Request(plan.Id);
        await Approve(requested.Id);
        await Db(db => db.Memberships.Where(m => m.Id == requested.Id).ExecuteUpdateAsync(s => s
            .SetProperty(m => m.ReviewedAt, Fixture.Clock.UtcNow.AddDays(-40))
            .SetProperty(m => m.RequestedAt, Fixture.Clock.UtcNow.AddDays(-41))));

        var trends = await Memberships(r => r.GetTrends(3, approvalWindowDays: 30, CancellationToken.None));

        Assert.Null(trends.AverageMembershipApprovalHours);
    }
}
