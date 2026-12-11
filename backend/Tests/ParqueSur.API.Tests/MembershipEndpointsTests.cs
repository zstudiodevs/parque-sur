using System.Net;
using System.Net.Http.Json;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Pagination;
using ParqueSur.Sports.Contracts.Dtos;

namespace ParqueSur.API.Tests;

/// <summary>
/// Afiliaciones, inscripciones y entrenadores de punta a punta: los tres módulos reales juntos (Members completa con los
/// datos de Users y los aranceles de Sports).
/// </summary>
public class MembershipEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    private sealed record Club(Session Admin, Session Holder, PlanDto Plan, SportDto Sport, CategoryDto Category, MembershipDto Membership);

    /// <summary>Plan familiar de 10.000, hockey con arancel de 1.500 y la afiliación activa de Juana.</summary>
    private async Task<Club> CreateClub()
    {
        var admin = await SignInAdmin();
        var holder = await SignIn("juana@parquesur.test", "Juana");
        var plan = await CreatePlan(admin.Client);
        var (sport, category) = await CreateSport(admin.Client);
        var membership = await ActiveMembership(admin.Client, holder, plan.Id);
        return new Club(admin, holder, plan, sport, category, membership);
    }

    // --- Autogestión -----------------------------------------------------------------------------

    [Fact]
    public async Task GetMine_WithoutMembership_ReturnsNotFoundWithCode()
    {
        var user = await SignIn("juana@parquesur.test");

        await Problem(await user.Client.GetAsync("/api/Memberships/me", Ct), HttpStatusCode.NotFound, "NoMembership");
    }

    [Fact]
    public async Task RequestAndApprove_MembershipBecomesActiveWithHolderData()
    {
        var admin = await SignInAdmin();
        var holder = await SignIn("juana@parquesur.test", "Juana");
        var plan = await CreatePlan(admin.Client);

        var requested = await Read<MembershipDto>(await holder.Client.PostAsJsonAsync("/api/Memberships/me", new RequestMembershipRequest(plan.Id), Json, Ct));
        var approved = await Read<MembershipDto>(await admin.Client.PostAsJsonAsync($"/api/Memberships/{requested.Id}/approve", new ApproveMembershipRequest(null), Json, Ct));
        var mine = await Read<MembershipDto>(await holder.Client.GetAsync("/api/Memberships/me", Ct));

        Assert.Equal((MembershipStatus.Pending, MembershipStatus.Active), (requested.Status, approved.Status));
        Assert.Equal(approved.Id, mine.Id);
        var member = Assert.Single(mine.Members);
        Assert.Equal(("Juana", holder.Email, Gender.Female, true), (member.FirstName, member.Email, member.Gender, member.IsHolder));
        Assert.NotNull(member.MemberNumber);
        Assert.Equal(10000, mine.MonthlyTotal);
    }

    [Fact]
    public async Task RequestMembership_Twice_ReturnsConflictWithCode()
    {
        var club = await CreateClub();

        var response = await club.Holder.Client.PostAsJsonAsync("/api/Memberships/me", new RequestMembershipRequest(club.Plan.Id), Json, Ct);

        await Problem(response, HttpStatusCode.Conflict, "UserAlreadyMember");
    }

    [Fact]
    public async Task EnrollAndApprove_AddsSportFeeToMonthlyTotal()
    {
        var club = await CreateClub();
        var memberId = club.Membership.Members[0].Id;

        var pending = await Read<MembershipDto>(await club.Holder.Client.PostAsJsonAsync(
            $"/api/Memberships/me/members/{memberId}/enrollments", new EnrollRequest(club.Category.Id), Json, Ct));
        var enrollment = pending.Members[0].Enrollments.Single();
        var approved = await Read<MembershipDto>(await club.Admin.Client.PostAsync(
            $"/api/Memberships/{club.Membership.Id}/enrollments/{enrollment.Id}/approve", null, Ct));

        Assert.Equal((EnrollmentStatus.Pending, "Hockey", "Primera"), (enrollment.Status, enrollment.SportName, enrollment.CategoryName));
        Assert.Equal(10000, pending.MonthlyTotal);
        Assert.Equal(EnrollmentStatus.Active, approved.Members[0].Enrollments.Single().Status);
        Assert.Equal(new EnrollmentFeeDto(enrollment.Id, memberId, club.Sport.Id, "Hockey", 1500), Assert.Single(approved.SportFees));
        Assert.Equal(11500, approved.MonthlyTotal);
    }

    [Fact]
    public async Task SuspendAndReactivate_EnrollmentsFollowTheMembership()
    {
        var club = await CreateClub();
        var memberId = club.Membership.Members[0].Id;
        await Read<MembershipDto>(await club.Admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{club.Membership.Id}/members/{memberId}/enrollments", new EnrollRequest(club.Category.Id), Json, Ct));

        var suspended = await Read<MembershipDto>(await club.Admin.Client.PostAsync($"/api/Memberships/{club.Membership.Id}/suspend", null, Ct));
        var reactivated = await Read<MembershipDto>(await club.Admin.Client.PostAsync($"/api/Memberships/{club.Membership.Id}/reactivate", null, Ct));

        Assert.Equal((EnrollmentStatus.Suspended, 10000m), (suspended.Members[0].Enrollments.Single().Status, suspended.MonthlyTotal));
        Assert.Equal((EnrollmentStatus.Active, 11500m), (reactivated.Members[0].Enrollments.Single().Status, reactivated.MonthlyTotal));
    }

    [Fact]
    public async Task Enroll_CategoryNotAcceptingGender_ReturnsBadRequestWithCode()
    {
        var club = await CreateClub();
        var men = await Read<CategoryDto>(await club.Admin.Client.PostAsJsonAsync(
            $"/api/Sports/{club.Sport.Id}/categories", new SaveCategoryRequest("Caballeros", CategoryGender.Male, null, null), Json, Ct),
            HttpStatusCode.Created);

        var response = await club.Holder.Client.PostAsJsonAsync(
            $"/api/Memberships/me/members/{club.Membership.Members[0].Id}/enrollments", new EnrollRequest(men.Id), Json, Ct);

        await Problem(response, HttpStatusCode.BadRequest, "CategoryGenderMismatch");
    }

    [Fact]
    public async Task GroupManagement_OnlyByHolder()
    {
        var club = await CreateClub();
        var adult = await SignIn("tomas@parquesur.test", "Tomás", gender: Gender.Male);

        var withAdult = await Read<MembershipDto>(await club.Holder.Client.PostAsJsonAsync(
            "/api/Memberships/me/members/account", new AddMemberWithAccountRequest(adult.Email), Json, Ct));
        var withdraw = await adult.Client.PostAsync("/api/Memberships/me/withdraw", null, Ct);
        var enrollHolder = await adult.Client.PostAsJsonAsync(
            $"/api/Memberships/me/members/{club.Membership.Members[0].Id}/enrollments", new EnrollRequest(club.Category.Id), Json, Ct);

        Assert.Equal(("Tomás", MemberStatus.Pending), (withAdult.Members[1].FirstName, withAdult.Members[1].Status));
        await Problem(withdraw, HttpStatusCode.Forbidden, "NotMembershipHolder");
        await Problem(enrollHolder, HttpStatusCode.Forbidden, "CannotManageMember");
    }

    [Fact]
    public async Task AddMinor_AndRemoveHim()
    {
        var club = await CreateClub();

        var withMinor = await Read<MembershipDto>(await club.Holder.Client.PostAsJsonAsync(
            "/api/Memberships/me/members/minor", new AddMinorRequest("Lucía", "Pérez", Today.AddYears(-8), Gender.Female), Json, Ct));
        var minor = withMinor.Members.Single(m => !m.IsHolder);
        var removed = await Read<MembershipDto>(await club.Holder.Client.DeleteAsync($"/api/Memberships/me/members/{minor.Id}", Ct));

        Assert.Equal(("Lucía", MemberStatus.Pending), (minor.FirstName, minor.Status));
        Assert.Equal(MemberStatus.Removed, removed.Members.Single(m => m.Id == minor.Id).Status);
    }

    // --- Administración --------------------------------------------------------------------------

    [Fact]
    public async Task CreateByAdmin_ReturnsCreatedWithLocation()
    {
        var admin = await SignInAdmin();
        var user = await SignIn("juana@parquesur.test");
        var plan = await CreatePlan(admin.Client);

        var response = await admin.Client.PostAsJsonAsync("/api/Memberships", new CreateMembershipRequest(user.Email, plan.Id), Json, Ct);

        var membership = await Read<MembershipDto>(response, HttpStatusCode.Created);
        Assert.Equal(MembershipStatus.Active, membership.Status);
        Assert.Equal($"/api/Memberships/{membership.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(membership.Id, (await Read<MembershipDto>(await admin.Client.GetAsync(response.Headers.Location, Ct))).Id);
    }

    [Fact]
    public async Task CreateByAdmin_UnknownEmail_ReturnsNotFoundWithCode()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client);

        var response = await admin.Client.PostAsJsonAsync("/api/Memberships", new CreateMembershipRequest("nadie@parquesur.test", plan.Id), Json, Ct);

        await Problem(response, HttpStatusCode.NotFound, "MemberUserNotFound");
    }

    [Fact]
    public async Task InvalidTransition_ReturnsBadRequestWithCode()
    {
        var admin = await SignInAdmin();
        var holder = await SignIn("juana@parquesur.test");
        var plan = await CreatePlan(admin.Client);
        var requested = await Read<MembershipDto>(await holder.Client.PostAsJsonAsync("/api/Memberships/me", new RequestMembershipRequest(plan.Id), Json, Ct));

        var response = await admin.Client.PostAsync($"/api/Memberships/{requested.Id}/suspend", null, Ct);

        await Problem(response, HttpStatusCode.BadRequest, "MembershipInvalidStatus");
    }

    [Fact]
    public async Task Search_FindsByHolderNameWithStatusFromQuery()
    {
        var club = await CreateClub();

        var found = await Read<PagedResult<MembershipSummaryDto>>(
            await club.Admin.Client.GetAsync("/api/Memberships?status=Active&search=juana&page=1&pageSize=10", Ct));
        var none = await Read<PagedResult<MembershipSummaryDto>>(await club.Admin.Client.GetAsync("/api/Memberships?status=Pending", Ct));

        var summary = Assert.Single(found.Items);
        Assert.Equal((club.Membership.Id, "Juana Pérez", club.Holder.Email), (summary.Id, summary.HolderName, summary.HolderEmail));
        Assert.Equal((1, 10), (found.Page, found.PageSize));
        Assert.Equal(0, none.Total);
    }

    [Fact]
    public async Task Dashboard_ReflectsTheClub()
    {
        var club = await CreateClub();
        var memberId = club.Membership.Members[0].Id;
        await Read<MembershipDto>(await club.Admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{club.Membership.Id}/members/{memberId}/enrollments", new EnrollRequest(club.Category.Id), Json, Ct));
        var client = club.Admin.Client;

        var stats = await Read<MembershipStatsDto>(await client.GetAsync("/api/Memberships/stats", Ct));
        var revenue = await Read<RevenueStatsDto>(await client.GetAsync("/api/Memberships/stats/revenue", Ct));
        var composition = await Read<CompositionStatsDto>(await client.GetAsync("/api/Memberships/stats/composition", Ct));
        var alerts = await Read<AlertsDto>(await client.GetAsync("/api/Memberships/stats/alerts", Ct));
        var trends = await Read<TrendsDto>(await client.GetAsync("/api/Memberships/stats/trends?months=3", Ct));
        var sportStats = await Read<List<SportEnrollmentStatsDto>>(await client.GetAsync("/api/Enrollments/stats", Ct));

        Assert.Equal(new MembershipStatsDto(1, 1, 0, 0, 0, 0), stats);
        Assert.Equal((10000m, 1500m, 11500m), (revenue.PlanFees, revenue.SportFees, revenue.Total));
        Assert.Equal((1, 0), (composition.ActiveMembers, composition.MinorsWithoutAccount));
        Assert.Equal(Today.Year + 1, alerts.CategoryYear);
        Assert.Equal(3, trends.Months.Count);
        Assert.Equal((club.Sport.Id, 1), (sportStats.Single().SportId, sportStats.Single().ActiveCount));
    }

    // --- Inscripciones (Admin) -------------------------------------------------------------------

    [Fact]
    public async Task EnrollmentsAdmin_ListCountChangeCategoryAndEnd()
    {
        var club = await CreateClub();
        var memberId = club.Membership.Members[0].Id;
        var enrolled = await Read<MembershipDto>(await club.Holder.Client.PostAsJsonAsync(
            $"/api/Memberships/me/members/{memberId}/enrollments", new EnrollRequest(club.Category.Id), Json, Ct));
        var enrollmentId = enrolled.Members[0].Enrollments.Single().Id;
        var client = club.Admin.Client;
        var reserve = await Read<CategoryDto>(await client.PostAsJsonAsync(
            $"/api/Sports/{club.Sport.Id}/categories", new SaveCategoryRequest("Reserva", CategoryGender.Female, null, null), Json, Ct),
            HttpStatusCode.Created);

        var pending = await Read<PagedResult<EnrollmentSummaryDto>>(await client.GetAsync($"/api/Enrollments?status=Pending&sportId={club.Sport.Id}", Ct));
        var counts = await Read<List<CategoryEnrollmentCountDto>>(await client.GetAsync($"/api/Enrollments/counts?sportId={club.Sport.Id}", Ct));
        var moved = await Read<MembershipDto>(await client.PutAsJsonAsync(
            $"/api/Memberships/{club.Membership.Id}/enrollments/{enrollmentId}/category", new ChangeEnrollmentCategoryRequest(reserve.Id), Json, Ct));
        var ended = await Read<MembershipDto>(await client.DeleteAsync($"/api/Memberships/{club.Membership.Id}/enrollments/{enrollmentId}", Ct));

        Assert.Equal(("Juana Pérez", "Hockey", "Primera"), (pending.Items.Single().MemberName, pending.Items.Single().SportName, pending.Items.Single().CategoryName));
        Assert.Equal([new CategoryEnrollmentCountDto(club.Category.Id, 0, 1)], counts);
        Assert.Equal("Reserva", moved.Members[0].Enrollments.Single().CategoryName);
        Assert.Equal(EnrollmentStatus.Ended, ended.Members[0].Enrollments.Single().Status);
    }

    [Fact]
    public async Task Bonification_ErrorsCarryTheirCode()
    {
        var club = await CreateClub();
        var enrolled = await Read<MembershipDto>(await club.Admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{club.Membership.Id}/members/{club.Membership.Members[0].Id}/enrollments", new EnrollRequest(club.Category.Id), Json, Ct));
        var route = $"/api/Memberships/{club.Membership.Id}/enrollments/{enrolled.Members[0].Enrollments.Single().Id}";

        await Problem(await club.Admin.Client.PostAsync($"{route}/unbonify", null, Ct), HttpStatusCode.BadRequest, "EnrollmentNotBonified");
        await Read<MembershipDto>(await club.Admin.Client.PostAsync($"{route}/bonify", null, Ct));
        await Problem(await club.Admin.Client.PostAsync($"{route}/bonify", null, Ct), HttpStatusCode.BadRequest, "EnrollmentAlreadyBonified");
        await Problem(
            await club.Admin.Client.PostAsync($"/api/Memberships/{club.Membership.Id}/enrollments/{Guid.NewGuid()}/bonify", null, Ct),
            HttpStatusCode.NotFound);
        // El socio no se bonifica a sí mismo
        await AssertStatus(await club.Holder.Client.PostAsync($"{route}/bonify", null, Ct), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ChangePlan_ErrorsCarryTheirCode()
    {
        var club = await CreateClub();
        var individual = await CreatePlan(club.Admin.Client, "Individual", PlanKind.Individual);
        await Read<MembershipDto>(await club.Holder.Client.PostAsJsonAsync(
            "/api/Memberships/me/members/minor", new AddMinorRequest("Lucía", "Pérez", Today.AddYears(-8), Gender.Female), Json, Ct));

        await Problem(
            await club.Admin.Client.PutAsJsonAsync($"/api/Memberships/{club.Membership.Id}/plan", new ChangePlanRequest(individual.Id), Json, Ct),
            HttpStatusCode.BadRequest, "IndividualPlanMemberLimit");
        await Problem(
            await club.Admin.Client.PutAsJsonAsync($"/api/Memberships/{club.Membership.Id}/plan", new ChangePlanRequest(Guid.NewGuid()), Json, Ct),
            HttpStatusCode.NotFound, "PlanNotFound");
        // Un plan bonificado no se ofrece al público
        await Problem(
            await club.Admin.Client.PostAsJsonAsync("/api/Plans", new CreatePlanRequest("Personal", PlanKind.Individual, null, true, true), Json, Ct),
            HttpStatusCode.BadRequest, "BonifiedPlanCannotBePublic");
    }

    [Fact]
    public async Task RejectEnrollment_KeepsReason()
    {
        var club = await CreateClub();
        var enrolled = await Read<MembershipDto>(await club.Holder.Client.PostAsJsonAsync(
            $"/api/Memberships/me/members/{club.Membership.Members[0].Id}/enrollments", new EnrollRequest(club.Category.Id), Json, Ct));
        var enrollmentId = enrolled.Members[0].Enrollments.Single().Id;

        var rejected = await Read<MembershipDto>(await club.Admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{club.Membership.Id}/enrollments/{enrollmentId}/reject", new RejectEnrollmentRequest("Cupo completo"), Json, Ct));
        var rejectAgain = await club.Admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{club.Membership.Id}/enrollments/{enrollmentId}/reject", new RejectEnrollmentRequest("Otra vez"), Json, Ct);

        var enrollment = rejected.Members[0].Enrollments.Single();
        Assert.Equal((EnrollmentStatus.Rejected, "Cupo completo"), (enrollment.Status, enrollment.RejectionReason));
        await Problem(rejectAgain, HttpStatusCode.BadRequest, "EnrollmentInvalidStatus");
    }

    // --- Entrenadores ----------------------------------------------------------------------------

    [Fact]
    public async Task Coaches_AssignShowInDashboardAndEnd()
    {
        var club = await CreateClub();
        await Read<MembershipDto>(await club.Admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{club.Membership.Id}/members/{club.Membership.Members[0].Id}/enrollments", new EnrollRequest(club.Category.Id), Json, Ct));

        var assignment = await Read<CoachAssignmentDto>(await club.Admin.Client.PostAsJsonAsync(
            "/api/Coaches", new AssignCoachRequest($"  {club.Holder.Email.ToUpperInvariant()} ", club.Category.Id, CoachRole.HeadCoach, null), Json, Ct));
        var dashboard = await Read<CoachDashboardDto>(await club.Holder.Client.GetAsync("/api/Coaches/me", Ct));
        var listed = await Read<List<CoachAssignmentDto>>(await club.Admin.Client.GetAsync($"/api/Coaches?sportId={club.Sport.Id}", Ct));
        var end = await club.Admin.Client.PostAsync($"/api/Coaches/{assignment.Id}/end", null, Ct);

        Assert.Equal(("Juana", "Hockey", "Primera", Today, true), (assignment.FirstName, assignment.SportName, assignment.CategoryName, assignment.From, assignment.IsCurrent));
        var category = dashboard.Sports.Single().Categories.Single();
        Assert.Equal((club.Category.Id, CoachRole.HeadCoach, 1), (category.CategoryId, category.Role, category.ActiveCount));
        Assert.Equal([assignment.Id], listed.Select(a => a.Id));
        await AssertStatus(end, HttpStatusCode.NoContent);
        // Empezaba hoy: no deja historial
        Assert.Empty((await Read<CoachDashboardDto>(await club.Holder.Client.GetAsync("/api/Coaches/me", Ct))).Sports);
    }

    [Fact]
    public async Task Coaches_ErrorsCarryTheirCode()
    {
        var club = await CreateClub();
        var notMember = await SignIn("tomas@parquesur.test", "Tomás");

        await Problem(await club.Admin.Client.PostAsJsonAsync(
                "/api/Coaches", new AssignCoachRequest(notMember.Email, club.Category.Id, CoachRole.HeadCoach, null), Json, Ct),
            HttpStatusCode.BadRequest, "CoachNotActiveMember");
        await Problem(await club.Admin.Client.PostAsJsonAsync(
                "/api/Coaches", new AssignCoachRequest("nadie@parquesur.test", club.Category.Id, CoachRole.HeadCoach, null), Json, Ct),
            HttpStatusCode.NotFound, "MemberUserNotFound");
        await Problem(await club.Admin.Client.PostAsync($"/api/Coaches/{Guid.NewGuid()}/end", null, Ct), HttpStatusCode.NotFound, "CoachAssignmentNotFound");
    }
}
