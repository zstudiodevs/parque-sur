using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Application.Tests;

public class CoachesServiceTests : MembersServiceTest
{
    private readonly ICoachesService service;

    public CoachesServiceTests()
    {
        service = CoachesService();
    }

    private static CoachAssignmentDataDto Assignment(
        Guid userId, Guid sportId, Guid categoryId, CoachRole role = CoachRole.HeadCoach, DateOnly? from = null, DateOnly? to = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), userId, sportId, categoryId, role, from ?? Today.AddDays(-10), to);

    // --- Panel del entrenador --------------------------------------------------------------------

    [Fact]
    public async Task GetMyDashboard_NotACoach_ReturnsEmptyWithoutMoreQueries()
    {
        var userId = Guid.NewGuid();
        coaches.GetCurrentAssignmentsOfUser(userId, Arg.Any<CancellationToken>()).Returns([]);

        var dashboard = Success(await service.GetMyDashboardAsync(userId, Ct));

        Assert.Empty(dashboard.Sports);
        await catalog.DidNotReceiveWithAnyArgs().GetCategories(default!, Ct);
        await memberships.DidNotReceiveWithAnyArgs().GetAllEnrollmentCounts(Ct);
    }

    [Fact]
    public async Task GetMyDashboard_GroupsBySportWithCategoryCounts()
    {
        var userId = Guid.NewGuid();
        var hockeyId = Guid.NewGuid();
        var sub14 = CategoryInfo(hockeyId, "Hockey", "Sub 14", CategoryGender.Female, 13, 14);
        var primera = CategoryInfo(hockeyId, "Hockey", "Primera", CategoryGender.Female);
        var m15 = CategoryInfo(sportName: "Fútbol", name: "M15", gender: CategoryGender.Male, minAge: 14, maxAge: 15, isAvailable: false);
        GivenCategories(sub14, primera, m15);
        coaches.GetCurrentAssignmentsOfUser(userId, Arg.Any<CancellationToken>()).Returns(
        [
            Assignment(userId, hockeyId, primera.Id, CoachRole.Assistant),
            Assignment(userId, hockeyId, sub14.Id, CoachRole.Assistant, Today.AddDays(-5)),
            Assignment(userId, hockeyId, sub14.Id, CoachRole.HeadCoach, Today.AddDays(-20)),
            Assignment(userId, m15.SportId, m15.Id),
            Assignment(userId, Guid.NewGuid(), Guid.NewGuid()), // la categoría ya no existe en Sports
        ]);
        memberships.GetAllEnrollmentCounts(Arg.Any<CancellationToken>()).Returns(
        [
            new SportCategoryEnrollmentCountDto(hockeyId, sub14.Id, 3, 1),
            new SportCategoryEnrollmentCountDto(hockeyId, primera.Id, 5, 0),
        ]);

        var sports = Success(await service.GetMyDashboardAsync(userId, Ct)).Sports;

        Assert.Equal(
            [(m15.SportId, "Fútbol", 0, 0), (hockeyId, "Hockey", 8, 1)],
            sports.Select(s => (s.SportId, s.SportName, s.ActiveCount, s.PendingCount)));
        Assert.Equal(
            [new CoachCategoryDto(m15.Id, "M15", CategoryGender.Male, 14, 15, false, CoachRole.HeadCoach, Today.AddDays(-10), 0, 0)],
            sports[0].Categories);
        // Misma categoría con dos roles: una vez, con el de principal; con edad mínima antes que sin límite
        Assert.Equal(
            [
                new CoachCategoryDto(sub14.Id, "Sub 14", CategoryGender.Female, 13, 14, true, CoachRole.HeadCoach, Today.AddDays(-20), 3, 1),
                new CoachCategoryDto(primera.Id, "Primera", CategoryGender.Female, null, null, true, CoachRole.Assistant, Today.AddDays(-10), 5, 0),
            ],
            sports[1].Categories);
    }

    // --- Plantel ----------------------------------------------------------------------------------

    private static CategoryRosterEntryDto AccountEntry(
        Guid userId, Guid holderUserId, EnrollmentStatus status = EnrollmentStatus.Active, bool isHolder = false) =>
        new(Guid.NewGuid(), status, Guid.NewGuid(), userId, 100, isHolder, null, null, null, null, holderUserId);

    private static CategoryRosterEntryDto MinorEntry(
        string firstName, DateOnly birthDate, Guid holderUserId, EnrollmentStatus status = EnrollmentStatus.Active) =>
        new(Guid.NewGuid(), status, Guid.NewGuid(), null, 101, false, firstName, "Pérez", birthDate, Gender.Female, holderUserId);

    [Fact]
    public async Task GetMyRoster_NotCoachOfCategory_ReturnsForbidden()
    {
        var userId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        // Entrena otra categoría
        coaches.GetCurrentAssignmentsOfUser(userId, Arg.Any<CancellationToken>()).Returns([Assignment(userId, Guid.NewGuid(), Guid.NewGuid())]);

        AssertFailure(await service.GetMyRosterAsync(userId, categoryId, Ct), OperationErrorType.Forbidden, "NotCoachOfCategory");
        await memberships.DidNotReceiveWithAnyArgs().GetCategoryRoster(default, Ct);
    }

    [Fact]
    public async Task GetMyRoster_CategoryNoLongerInSports_ReturnsNotFound()
    {
        var userId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        coaches.GetCurrentAssignmentsOfUser(userId, Arg.Any<CancellationToken>()).Returns([Assignment(userId, Guid.NewGuid(), categoryId)]);

        AssertFailure(await service.GetMyRosterAsync(userId, categoryId, Ct), OperationErrorType.NotFound, "EnrollmentCategoryNotFound");
    }

    [Fact]
    public async Task GetMyRoster_CompletesPlayersWithContactsAndGuardians()
    {
        var coachId = Guid.NewGuid();
        var category = CategoryInfo(sportName: "Hockey", name: "Sub 16", minAge: 15, maxAge: 16);
        GivenCategories(category);
        coaches.GetCurrentAssignmentsOfUser(coachId, Arg.Any<CancellationToken>())
            .Returns([Assignment(coachId, category.SportId, category.Id, CoachRole.Assistant)]);
        var holder = User("Marta", "Gómez", birthDate: new DateOnly(1980, 3, 1)) with { PhoneNumber = "+5491122223333" };
        var teen = User("Tomás", "Gómez", birthDate: new DateOnly(2010, 6, 1), gender: Gender.Male) with { PhoneNumber = "+5491144445555" };
        var adult = User("Ana", "Álvarez", birthDate: new DateOnly(2000, 1, 1));
        GivenUsers(holder, teen, adult);
        var teenEntry = AccountEntry(teen.Id, holder.Id);
        var minorEntry = MinorEntry("Lucía", new DateOnly(2014, 4, 10), holder.Id, EnrollmentStatus.Pending);
        var adultEntry = AccountEntry(adult.Id, adult.Id, isHolder: true);
        memberships.GetCategoryRoster(category.Id, Arg.Any<CancellationToken>()).Returns([minorEntry, teenEntry, adultEntry]);

        var roster = Success(await service.GetMyRosterAsync(coachId, category.Id, Ct));

        Assert.Equal(
            (category.SportId, "Hockey", "Sub 16", CoachRole.Assistant, 2026, 2, 1),
            (roster.SportId, roster.SportName, roster.CategoryName, roster.Role, roster.SportAgeYear, roster.ActiveCount, roster.PendingCount));
        // Activos primero (por apellido), después los pendientes
        Assert.Equal(["Álvarez", "Gómez", "Pérez"], roster.Players.Select(p => p.LastName));

        var ana = roster.Players[0];
        Assert.Equal((adult.Email, (int?)26, (RosterContactDto?)null), (ana.Email, ana.SportAge, ana.Guardian));

        // Menor con cuenta: su contacto y el del titular
        var tomas = roster.Players[1];
        Assert.Equal(
            (teenEntry.EnrollmentId, true, teen.Email, "+5491144445555", (int?)16, (Gender?)Gender.Male),
            (tomas.EnrollmentId, tomas.HasAccount, tomas.Email, tomas.PhoneNumber, tomas.SportAge, tomas.Gender));
        Assert.Equal(new RosterContactDto("Marta", "Gómez", holder.Email, "+5491122223333"), tomas.Guardian);

        // Menor sin cuenta: sus datos vienen de Members y el contacto es el del titular
        var lucia = roster.Players[2];
        Assert.Equal(
            ("Lucía", false, (string?)null, EnrollmentStatus.Pending, (int?)12),
            (lucia.FirstName, lucia.HasAccount, lucia.Email, lucia.Status, lucia.SportAge));
        Assert.Equal("Marta", lucia.Guardian?.FirstName);
    }

    [Fact]
    public async Task GetMyRoster_MissingAccount_KeepsThePlayerWithoutData()
    {
        var coachId = Guid.NewGuid();
        var category = CategoryInfo();
        GivenCategories(category);
        coaches.GetCurrentAssignmentsOfUser(coachId, Arg.Any<CancellationToken>()).Returns([Assignment(coachId, category.SportId, category.Id)]);
        memberships.GetCategoryRoster(category.Id, Arg.Any<CancellationToken>()).Returns([AccountEntry(Guid.NewGuid(), Guid.NewGuid())]);

        var player = Assert.Single(Success(await service.GetMyRosterAsync(coachId, category.Id, Ct)).Players);

        Assert.Equal(("", (DateOnly?)null, (int?)null, (RosterContactDto?)null), (player.FirstName, player.BirthDate, player.SportAge, player.Guardian));
    }

    [Fact]
    public async Task GetMyRoster_ByCommitteeOfTheSport_HasNoCoachRole()
    {
        var userId = Guid.NewGuid();
        var category = CategoryInfo();
        GivenCategories(category);
        committees.GetCurrentAssignmentsOfUser(userId, Arg.Any<CancellationToken>())
            .Returns([new CommitteeAssignmentDataDto(Guid.NewGuid(), Guid.NewGuid(), userId, category.SportId, Today, null)]);
        memberships.GetCategoryRoster(category.Id, Arg.Any<CancellationToken>()).Returns([]);

        var roster = Success(await service.GetMyRosterAsync(userId, category.Id, Ct));

        Assert.Equal((category.Id, (CoachRole?)null), (roster.CategoryId, roster.Role));
    }

    [Fact]
    public async Task GetMyRoster_ByCommitteeOfAnotherSport_ReturnsForbidden()
    {
        var userId = Guid.NewGuid();
        var category = CategoryInfo();
        GivenCategories(category);
        committees.GetCurrentAssignmentsOfUser(userId, Arg.Any<CancellationToken>())
            .Returns([new CommitteeAssignmentDataDto(Guid.NewGuid(), Guid.NewGuid(), userId, Guid.NewGuid(), Today, null)]);

        AssertFailure(await service.GetMyRosterAsync(userId, category.Id, Ct), OperationErrorType.Forbidden, "NotCoachOfCategory");
        await memberships.DidNotReceiveWithAnyArgs().GetCategoryRoster(default, Ct);
    }

    // --- Listado (Admin) -------------------------------------------------------------------------

    [Fact]
    public async Task Search_CompletesNamesAndOrders()
    {
        var hockeyId = Guid.NewGuid();
        var sub14 = CategoryInfo(hockeyId, "Hockey", "Sub 14");
        var primera = CategoryInfo(hockeyId, "Hockey", "Primera");
        var m15 = CategoryInfo(sportName: "Fútbol", name: "M15", gender: CategoryGender.Male);
        GivenCategories(sub14, primera, m15);
        var juana = User("Juana", "Pérez");
        var ana = User("Ana", "Pérez");
        var beatriz = User("Beatriz", "Pérez");
        var tomas = User("Tomás", "Gómez", gender: Gender.Male);
        GivenUsers(juana, ana, beatriz, tomas);
        var assistant = Assignment(juana.Id, hockeyId, sub14.Id, CoachRole.Assistant);
        var scheduled = Assignment(ana.Id, hockeyId, sub14.Id, from: Today.AddDays(5));
        var ended = Assignment(tomas.Id, m15.SportId, m15.Id, from: Today.AddDays(-30), to: Today.AddDays(-1));
        var unknownUser = Assignment(Guid.NewGuid(), hockeyId, primera.Id, from: Today.AddDays(-1));
        var head = Assignment(beatriz.Id, hockeyId, sub14.Id, to: Today);
        coaches.GetAssignments(hockeyId, true, Arg.Any<CancellationToken>()).Returns([assistant, scheduled, ended, unknownUser, head]);

        var result = Success(await service.SearchAsync(hockeyId, true, Ct));

        Assert.Equal(
            [(ended.Id, false), (unknownUser.Id, true), (scheduled.Id, false), (head.Id, true), (assistant.Id, true)],
            result.Select(a => (a.Id, a.IsCurrent)));
        Assert.Equal(
            new CoachAssignmentDto(assistant.Id, assistant.MemberId, juana.Id, "Juana", "Pérez", juana.Email, hockeyId, "Hockey",
                sub14.Id, "Sub 14", CategoryGender.Female, CoachRole.Assistant, assistant.From, null, true),
            result[^1]);
        Assert.Equal(("", "", ""), (result[1].FirstName, result[1].LastName, result[1].Email));
    }

    // --- Asignar ---------------------------------------------------------------------------------

    [Fact]
    public async Task Assign_FindsUserByTrimmedEmailAndUsesCategorySport()
    {
        var user = User("Juana");
        var category = CategoryInfo(sportName: "Hockey", name: "Sub 14");
        GivenUsers(user);
        GivenCategories(category);
        var from = Today.AddDays(3);
        var data = new CoachAssignmentDataDto(Guid.NewGuid(), Guid.NewGuid(), user.Id, category.SportId, category.Id, CoachRole.Assistant, from, null);
        coaches.Assign(user.Id, category.SportId, category.Id, CoachRole.Assistant, from, Arg.Any<CancellationToken>()).Returns(data);

        var result = Success(await service.AssignAsync(
            new AssignCoachRequest("  JUANA@parquesur.test ", category.Id, CoachRole.Assistant, from), Ct));

        Assert.Equal(("Juana", "Hockey", "Sub 14", false), (result.FirstName, result.SportName, result.CategoryName, result.IsCurrent));
    }

    [Fact]
    public async Task Assign_WithoutFrom_StartsToday()
    {
        var user = User();
        var category = CategoryInfo();
        GivenUsers(user);
        GivenCategories(category);
        coaches.Assign(default, default, default, default, default, Ct)
            .ReturnsForAnyArgs(new CoachAssignmentDataDto(Guid.NewGuid(), Guid.NewGuid(), user.Id, category.SportId, category.Id, CoachRole.HeadCoach, Today, null));

        Success(await service.AssignAsync(new AssignCoachRequest(user.Email, category.Id, CoachRole.HeadCoach, null), Ct));

        await coaches.Received(1).Assign(user.Id, category.SportId, category.Id, CoachRole.HeadCoach, Today, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Assign_UnknownUser_ReturnsNotFound()
    {
        var category = CategoryInfo();
        GivenCategories(category);

        var result = await service.AssignAsync(new AssignCoachRequest("nadie@parquesur.test", category.Id, CoachRole.HeadCoach, null), Ct);

        AssertFailure(result, OperationErrorType.NotFound, "MemberUserNotFound");
        await coaches.DidNotReceiveWithAnyArgs().Assign(default, default, default, default, default, Ct);
    }

    [Fact]
    public async Task Assign_UnknownCategory_ReturnsNotFound()
    {
        var user = User();
        GivenUsers(user);

        var result = await service.AssignAsync(new AssignCoachRequest(user.Email, Guid.NewGuid(), CoachRole.HeadCoach, null), Ct);

        AssertFailure(result, OperationErrorType.NotFound, "EnrollmentCategoryNotFound");
        await coaches.DidNotReceiveWithAnyArgs().Assign(default, default, default, default, default, Ct);
    }

    [Fact]
    public async Task Assign_UnavailableCategory_ReturnsValidation()
    {
        var user = User();
        var category = CategoryInfo(isAvailable: false);
        GivenUsers(user);
        GivenCategories(category);

        var result = await service.AssignAsync(new AssignCoachRequest(user.Email, category.Id, CoachRole.HeadCoach, null), Ct);

        AssertFailure(result, OperationErrorType.Validation, "CoachCategoryNotAvailable");
        await coaches.DidNotReceiveWithAnyArgs().Assign(default, default, default, default, default, Ct);
    }

    [Fact]
    public async Task Assign_NotActiveMember_ReturnsValidation()
    {
        var user = User();
        var category = CategoryInfo();
        GivenUsers(user);
        GivenCategories(category);
        coaches.Assign(default, default, default, default, default, Ct).ThrowsAsyncForAnyArgs(new CoachNotActiveMemberException(user.Id));

        var result = await service.AssignAsync(new AssignCoachRequest(user.Email, category.Id, CoachRole.HeadCoach, null), Ct);

        AssertFailure(result, OperationErrorType.Validation, "CoachNotActiveMember");
    }

    // --- Terminar --------------------------------------------------------------------------------

    [Fact]
    public async Task End_DelegatesToRepository()
    {
        var id = Guid.NewGuid();

        Assert.True(Success(await service.EndAsync(id, Ct)));
        await coaches.Received(1).End(id, Arg.Any<CancellationToken>());
    }

    // --- Notificaciones --------------------------------------------------------------------------

    [Fact]
    public async Task Assign_NotifiesCoach()
    {
        var user = User("Juana");
        var category = CategoryInfo(sportName: "Hockey", name: "Sub 14");
        GivenUsers(user);
        GivenCategories(category);
        var from = new DateOnly(2026, 10, 1);
        coaches.Assign(default, default, default, default, default, Ct)
            .ReturnsForAnyArgs(new CoachAssignmentDataDto(Guid.NewGuid(), Guid.NewGuid(), user.Id, category.SportId, category.Id, CoachRole.Assistant, from, null));

        Success(await service.AssignAsync(new AssignCoachRequest(user.Email, category.Id, CoachRole.Assistant, from), Ct));

        var notification = PublishedTo(user.Id);
        Assert.Equal(
            ("CoachAssigned", "Eres ayudante de Sub 14", "Te asignaron como ayudante de Sub 14 (Hockey) desde el 01/10/2026.", "/coach"),
            (notification.Type.ToString(), notification.Title, notification.Body, notification.Link));
    }

    [Fact]
    public async Task End_NotifiesCoachWithCategoryName()
    {
        var user = User();
        var category = CategoryInfo(sportName: "Hockey", name: "Primera");
        GivenCategories(category);
        var assignment = Assignment(user.Id, category.SportId, category.Id);
        coaches.End(assignment.Id, Arg.Any<CancellationToken>()).Returns(assignment with { To = Today.AddDays(-1) });

        Success(await service.EndAsync(assignment.Id, Ct));

        var notification = PublishedTo(user.Id);
        Assert.Equal(
            ("CoachEnded", "Terminó tu asignación en Primera", "Ya no figuras como entrenador principal de Primera (Hockey)."),
            (notification.Type.ToString(), notification.Title, notification.Body));
    }

    [Fact]
    public async Task Assign_PublisherFails_StillSucceeds()
    {
        var user = User();
        var category = CategoryInfo();
        GivenUsers(user);
        GivenCategories(category);
        coaches.Assign(default, default, default, default, default, Ct)
            .ReturnsForAnyArgs(new CoachAssignmentDataDto(Guid.NewGuid(), Guid.NewGuid(), user.Id, category.SportId, category.Id, CoachRole.HeadCoach, Today, null));
        notifications.PublishAsync(default!, Ct).ThrowsAsyncForAnyArgs(new InvalidOperationException("caído"));

        // El publicador real nunca lanza; aun así, un fallo al publicar no convierte en error la asignación ya guardada
        var result = await service.AssignAsync(new AssignCoachRequest(user.Email, category.Id, CoachRole.HeadCoach, null), Ct);

        Assert.Equal(user.Id, Success(result).UserId);
    }

    [Fact]
    public async Task End_Unknown_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        coaches.End(id, Arg.Any<CancellationToken>()).ThrowsAsync(new CoachAssignmentNotFoundException(id));

        AssertFailure(await service.EndAsync(id, Ct), OperationErrorType.NotFound, "CoachAssignmentNotFound");
    }
}
