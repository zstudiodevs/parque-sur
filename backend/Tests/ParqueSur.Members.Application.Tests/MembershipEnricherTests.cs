using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.Members.Application.Tests;

public class MembershipEnricherTests : MembersServiceTest
{
    // --- Socios ----------------------------------------------------------------------------------

    [Fact]
    public async Task Enrich_CompletesAccountMembersWithUserData()
    {
        var user = User("Juana", "Pérez", new DateOnly(1985, 3, 4), Gender.Female);
        GivenUsers(user);
        var membership = Membership(10000, AccountMember(user.Id, isHolder: true));

        var holder = (await Enricher().Enrich(membership, Ct)).Members.Single();

        Assert.Equal(
            ("Juana", "Pérez", user.Email, user.BirthDate, Gender.Female),
            (holder.FirstName, holder.LastName, holder.Email, holder.BirthDate, holder.Gender));
    }

    [Fact]
    public async Task Enrich_KeepsMinorOwnData()
    {
        var minor = Minor("Lucía", new DateOnly(2018, 1, 2), Gender.Female);

        var enriched = (await Enricher().Enrich(Membership(10000, minor), Ct)).Members.Single();

        Assert.Equal(minor with { Enrollments = enriched.Enrollments }, enriched);
    }

    [Fact]
    public async Task Enrich_UserNoLongerInDirectory_LeavesMemberAsIs()
    {
        var member = AccountMember(Guid.NewGuid());

        var enriched = (await Enricher().Enrich(Membership(10000, member), Ct)).Members.Single();

        Assert.Equal((string.Empty, (string?)null), (enriched.FirstName, enriched.Email));
    }

    // --- Inscripciones ---------------------------------------------------------------------------

    [Fact]
    public async Task Enrich_NamesEnrollmentsFromCatalog()
    {
        var category = CategoryInfo(sportName: "Hockey", name: "Sub 14", gender: CategoryGender.Female);
        GivenCategories(category);
        GivenSports(SportInfo(category.SportId, "Hockey"));
        var membership = Membership(10000, Minor(enrollments: Enrollment(category.SportId, category.Id)));

        var enrollment = (await Enricher().Enrich(membership, Ct)).Members.Single().Enrollments.Single();

        Assert.Equal(("Hockey", "Sub 14", CategoryGender.Female), (enrollment.SportName, enrollment.CategoryName, enrollment.CategoryGender));
    }

    [Fact]
    public async Task Enrich_CategoryNoLongerInCatalog_KeepsSportNameOnly()
    {
        var sportId = Guid.NewGuid();
        GivenSports(SportInfo(sportId, "Hockey"));
        var membership = Membership(10000, Minor(enrollments: [Enrollment(sportId, Guid.NewGuid()), Enrollment(Guid.NewGuid(), Guid.NewGuid())]));

        var enrollments = (await Enricher().Enrich(membership, Ct)).Members.Single().Enrollments;

        Assert.Equal([("Hockey", ""), ("", "")], enrollments.Select(e => (e.SportName, e.CategoryName)));
    }

    // --- Cuota -----------------------------------------------------------------------------------

    [Fact]
    public async Task Enrich_MonthlyTotalAddsCurrentFeeOfEachActiveEnrollment()
    {
        var hockey = CategoryInfo(sportName: "Hockey");
        var football = CategoryInfo(sportName: "Fútbol");
        var tennis = CategoryInfo(sportName: "Tenis");
        GivenCategories(hockey, football, tennis);
        GivenSports(SportInfo(hockey.SportId, "Hockey", 1500), SportInfo(football.SportId, "Fútbol", 2000), SportInfo(tennis.SportId, "Tenis", null));
        var active = Enrollment(hockey.SportId, hockey.Id);
        var pending = Enrollment(football.SportId, football.Id, EnrollmentStatus.Pending);
        var ended = Enrollment(football.SportId, football.Id, EnrollmentStatus.Ended);
        var withoutFee = Enrollment(tennis.SportId, tennis.Id);
        var minorActive = Enrollment(hockey.SportId, hockey.Id);
        var holderId = Guid.NewGuid();
        var minor = Minor(enrollments: minorActive);
        var membership = Membership(10000, AccountMember(holderId, isHolder: true, enrollments: [active, pending, ended, withoutFee]), minor);

        var enriched = await Enricher().Enrich(membership, Ct);

        Assert.Equal(
            [
                new EnrollmentFeeDto(active.Id, membership.Members[0].Id, hockey.SportId, "Hockey", 1500),
                new EnrollmentFeeDto(withoutFee.Id, membership.Members[0].Id, tennis.SportId, "Tenis", null),
                new EnrollmentFeeDto(minorActive.Id, minor.Id, hockey.SportId, "Hockey", 1500),
            ],
            enriched.SportFees);
        Assert.Equal(10000 + 1500 + 1500, enriched.MonthlyTotal);
    }

    [Fact]
    public async Task Enrich_SuspendedEnrollments_DoNotAddToTotal()
    {
        var category = CategoryInfo();
        GivenCategories(category);
        GivenSports(SportInfo(category.SportId, currentFee: 1500));
        var membership = Membership(10000, Minor(enrollments: [Enrollment(category.SportId, category.Id, EnrollmentStatus.Suspended)]));

        var enriched = await Enricher().Enrich(membership, Ct);

        Assert.Empty(enriched.SportFees);
        Assert.Equal(10000, enriched.MonthlyTotal);
    }

    [Fact]
    public async Task Enrich_PlanWithoutFee_TotalIsSportFeesOnly()
    {
        var category = CategoryInfo();
        GivenCategories(category);
        GivenSports(SportInfo(category.SportId, currentFee: 1500));

        var enriched = await Enricher().Enrich(Membership(null, Minor(enrollments: Enrollment(category.SportId, category.Id))), Ct);

        Assert.Equal(1500, enriched.MonthlyTotal);
    }

    /// <summary>El ejemplo del club: plan "Secretaría" bonificado de $30.000 y Hockey de $5.000 = cuota de $5.000.</summary>
    [Fact]
    public async Task Enrich_BonifiedPlan_ChargesOnlyTheSports()
    {
        var hockey = CategoryInfo(sportName: "Hockey");
        GivenCategories(hockey);
        GivenSports(SportInfo(hockey.SportId, "Hockey", 5000));
        var membership = BonifiedPlan(Membership(30000, AccountMember(Guid.NewGuid(), isHolder: true, enrollments: Enrollment(hockey.SportId, hockey.Id))));

        var enriched = await Enricher().Enrich(membership, Ct);

        // La cuota del plan se informa, pero no se cobra
        Assert.Equal(30000, enriched.CurrentFee!.Amount);
        Assert.Equal(5000, enriched.MonthlyTotal);
    }

    [Fact]
    public async Task Enrich_BonifiedEnrollment_IsListedButNotCharged()
    {
        var hockey = CategoryInfo(sportName: "Hockey");
        var tennis = CategoryInfo(sportName: "Tenis");
        GivenCategories(hockey, tennis);
        GivenSports(SportInfo(hockey.SportId, "Hockey", 5000), SportInfo(tennis.SportId, "Tenis", 3000));
        var bonified = Bonified(Enrollment(hockey.SportId, hockey.Id));
        var charged = Enrollment(tennis.SportId, tennis.Id);
        var holder = AccountMember(Guid.NewGuid(), isHolder: true, enrollments: [bonified, charged]);
        var membership = Membership(30000, holder);

        var enriched = await Enricher().Enrich(membership, Ct);

        Assert.Equal(
            [
                new EnrollmentFeeDto(bonified.Id, holder.Id, hockey.SportId, "Hockey", 5000, IsBonified: true),
                new EnrollmentFeeDto(charged.Id, holder.Id, tennis.SportId, "Tenis", 3000),
            ],
            enriched.SportFees);
        Assert.True(enriched.Members.Single().Enrollments.Single(e => e.Id == bonified.Id).IsBonified);
        Assert.Equal(30000 + 3000, enriched.MonthlyTotal);
    }

    [Fact]
    public async Task Enrich_BonifiedPlanAndEnrollments_TotalIsZero()
    {
        var hockey = CategoryInfo();
        GivenCategories(hockey);
        GivenSports(SportInfo(hockey.SportId, currentFee: 5000));
        var membership = BonifiedPlan(Membership(30000, Minor(enrollments: Bonified(Enrollment(hockey.SportId, hockey.Id)))));

        Assert.Equal(0, (await Enricher().Enrich(membership, Ct)).MonthlyTotal);
    }

    [Fact]
    public async Task Enrich_WithoutEnrollments_TotalIsPlanFee()
    {
        var enriched = await Enricher().Enrich(Membership(10000, Minor()), Ct);

        Assert.Empty(enriched.SportFees);
        Assert.Equal(10000, enriched.MonthlyTotal);
    }

    // --- Listado de inscripciones ----------------------------------------------------------------

    [Fact]
    public async Task EnrichPage_CompletesMemberAndCategoryNames()
    {
        var user = User("Juana", "Pérez");
        var category = CategoryInfo(sportName: "Hockey", name: "Sub 14");
        GivenUsers(user);
        GivenCategories(category);
        EnrollmentSummaryDto Row(Guid? userId, string memberName, Guid categoryId) =>
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), userId, 7, memberName, category.SportId, "", categoryId, "",
                EnrollmentStatus.Active, DateTime.UtcNow);
        PagedResult<EnrollmentSummaryDto> page = new(
            [Row(user.Id, "", category.Id), Row(null, "Lucía Pérez", category.Id), Row(Guid.NewGuid(), "", Guid.NewGuid())], 3, 1, 20);

        var enriched = await Enricher().Enrich(page, Ct);

        Assert.Equal(
            [("Juana Pérez", "Hockey", "Sub 14"), ("Lucía Pérez", "Hockey", "Sub 14"), ("", "", "")],
            enriched.Items.Select(i => (i.MemberName, i.SportName, i.CategoryName)));
        Assert.Equal((3, 1, 20), (enriched.Total, enriched.Page, enriched.PageSize));
    }

    [Fact]
    public async Task UsersById_ReturnsKnownUsersById()
    {
        var user = User();
        GivenUsers(user);

        var result = await Enricher().UsersById([user.Id, Guid.NewGuid()], Ct);

        Assert.Equal(user, Assert.Single(result).Value);
    }
}
