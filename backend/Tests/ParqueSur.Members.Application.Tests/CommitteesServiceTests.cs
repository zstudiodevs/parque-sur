using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Sports.Contracts.Catalog;

namespace ParqueSur.Members.Application.Tests;

public class CommitteesServiceTests : MembersServiceTest
{
    private readonly ICommitteesService service;
    private readonly Guid hockeyId = Guid.NewGuid();

    public CommitteesServiceTests()
    {
        service = CommitteesService();
        GivenSports(SportInfo(hockeyId, "Hockey"));
    }

    private static CommitteeAssignmentDataDto Assignment(Guid userId, Guid sportId, DateOnly? from = null, DateOnly? to = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), userId, sportId, from ?? Today.AddDays(-10), to);

    // --- Panel de la subcomisión -----------------------------------------------------------------

    [Fact]
    public async Task GetMyDashboard_NotInACommittee_ReturnsEmptyWithoutMoreQueries()
    {
        var userId = Guid.NewGuid();
        committees.GetCurrentAssignmentsOfUser(userId, Arg.Any<CancellationToken>()).Returns([]);

        Assert.Empty(Success(await service.GetMyDashboardAsync(userId, Ct)).Sports);
        await catalog.DidNotReceiveWithAnyArgs().GetAllSports(Ct);
    }

    [Fact]
    public async Task GetMyDashboard_ActiveCategoriesOfItsSportsWithCounts()
    {
        var userId = Guid.NewGuid();
        var sub14 = Guid.NewGuid();
        var primera = Guid.NewGuid();
        committees.GetCurrentAssignmentsOfUser(userId, Arg.Any<CancellationToken>())
            .Returns([Assignment(userId, hockeyId, Today.AddDays(-5))]);
        catalog.GetAllSports(Arg.Any<CancellationToken>()).Returns([
            new SportCatalogDto(Guid.NewGuid(), "Fútbol", true, [new CategoryCatalogDto(Guid.NewGuid(), "Primera", CategoryGender.Male, 18, null, true)]),
            new SportCatalogDto(hockeyId, "Hockey", true, [
                new CategoryCatalogDto(sub14, "Sub 14", CategoryGender.Female, 13, 14, true),
                new CategoryCatalogDto(primera, "Primera", CategoryGender.Female, 18, null, true),
                new CategoryCatalogDto(Guid.NewGuid(), "Veteranas", CategoryGender.Female, 35, null, false)]),
        ]);
        memberships.GetAllEnrollmentCounts(Arg.Any<CancellationToken>()).Returns([
            new SportCategoryEnrollmentCountDto(hockeyId, sub14, 8, 2),
            new SportCategoryEnrollmentCountDto(hockeyId, primera, 15, 0),
        ]);

        var sport = Assert.Single(Success(await service.GetMyDashboardAsync(userId, Ct)).Sports);

        Assert.Equal((hockeyId, "Hockey", Today.AddDays(-5), 23, 2), (sport.SportId, sport.SportName, sport.From, sport.ActiveCount, sport.PendingCount));
        Assert.Equal([("Sub 14", 8, 2), ("Primera", 15, 0)], sport.Categories.Select(c => (c.Name, c.ActiveCount, c.PendingCount)));
    }

    // --- Listado ---------------------------------------------------------------------------------

    [Fact]
    public async Task Search_CompletesNamesAndCurrentState()
    {
        var juana = User("Juana", "Pérez");
        var ana = User("Ana", "Álvarez");
        GivenUsers(juana, ana);
        var current = Assignment(juana.Id, hockeyId);
        var scheduled = Assignment(ana.Id, hockeyId, Today.AddDays(5));
        committees.GetAssignments(hockeyId, false, Arg.Any<CancellationToken>()).Returns([current, scheduled]);

        var result = Success(await service.SearchAsync(hockeyId, false, Ct));

        Assert.Equal(
            [("Álvarez", "Hockey", false), ("Pérez", "Hockey", true)],
            result.Select(a => (a.LastName, a.SportName, a.IsCurrent)));
        Assert.Equal(juana.Email, result[1].Email);
    }

    // --- Asignar ---------------------------------------------------------------------------------

    [Fact]
    public async Task Assign_FindsUserByTrimmedEmail_StartsTodayAndNotifies()
    {
        var user = User("Juana");
        GivenUsers(user);
        committees.Assign(user.Id, hockeyId, Today, Arg.Any<CancellationToken>())
            .Returns(Assignment(user.Id, hockeyId, Today));

        var result = Success(await service.AssignAsync(new AssignCommitteeRequest($"  {user.Email} ", hockeyId, null), Ct));

        Assert.Equal((user.Id, "Hockey", true), (result.UserId, result.SportName, result.IsCurrent));
        var notification = PublishedTo(user.Id);
        Assert.Equal(
            ("CommitteeAssigned", "Integras la subcomisión de Hockey",
                $"Desde el {Today:dd/MM/yyyy} gestionas los partidos y entrenamientos de todas las categorías de Hockey.", "/committee"),
            (notification.Type.ToString(), notification.Title, notification.Body, notification.Link));
    }

    [Fact]
    public async Task Assign_UnknownUser_ReturnsNotFound()
    {
        AssertFailure(
            await service.AssignAsync(new AssignCommitteeRequest("nadie@parquesur.test", hockeyId, null), Ct),
            OperationErrorType.NotFound, "MemberUserNotFound");
        await committees.DidNotReceiveWithAnyArgs().Assign(default, default, default, Ct);
    }

    [Fact]
    public async Task Assign_UnknownSport_ReturnsNotFound()
    {
        var user = User();
        GivenUsers(user);

        AssertFailure(
            await service.AssignAsync(new AssignCommitteeRequest(user.Email, Guid.NewGuid(), null), Ct),
            OperationErrorType.NotFound, "CommitteeSportNotFound");
    }

    [Fact]
    public async Task Assign_InactiveSport_ReturnsValidation()
    {
        var user = User();
        var inactiveId = Guid.NewGuid();
        GivenUsers(user);
        GivenSports(SportInfo(inactiveId) with { IsActive = false });

        AssertFailure(
            await service.AssignAsync(new AssignCommitteeRequest(user.Email, inactiveId, null), Ct),
            OperationErrorType.Validation, "CommitteeSportNotAvailable");
        await committees.DidNotReceiveWithAnyArgs().Assign(default, default, default, Ct);
    }

    [Fact]
    public async Task Assign_NotActiveMember_ReturnsValidation()
    {
        var user = User();
        GivenUsers(user);
        committees.Assign(default, default, default, Ct).ThrowsAsyncForAnyArgs(new CommitteeNotActiveMemberException(user.Id));

        AssertFailure(
            await service.AssignAsync(new AssignCommitteeRequest(user.Email, hockeyId, null), Ct),
            OperationErrorType.Validation, "CommitteeNotActiveMember");
    }

    [Fact]
    public async Task Assign_AlreadyAssigned_ReturnsConflict()
    {
        var user = User();
        GivenUsers(user);
        committees.Assign(default, default, default, Ct).ThrowsAsyncForAnyArgs(new CommitteeAlreadyAssignedException(hockeyId));

        AssertFailure(
            await service.AssignAsync(new AssignCommitteeRequest(user.Email, hockeyId, null), Ct),
            OperationErrorType.Conflict, "CommitteeAlreadyAssigned");
    }

    // --- Terminar --------------------------------------------------------------------------------

    [Fact]
    public async Task End_NotifiesTheMember()
    {
        var user = User();
        var assignment = Assignment(user.Id, hockeyId);
        committees.End(assignment.Id, Arg.Any<CancellationToken>()).Returns(assignment with { To = Today.AddDays(-1) });

        Assert.True(Success(await service.EndAsync(assignment.Id, Ct)));

        var notification = PublishedTo(user.Id);
        Assert.Equal(
            ("CommitteeEnded", "Dejaste la subcomisión de Hockey", "Ya no figuras en la subcomisión de Hockey."),
            (notification.Type.ToString(), notification.Title, notification.Body));
    }

    [Fact]
    public async Task End_Unknown_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        committees.End(id, Arg.Any<CancellationToken>()).ThrowsAsync(new CommitteeAssignmentNotFoundException(id));

        AssertFailure(await service.EndAsync(id, Ct), OperationErrorType.NotFound, "CommitteeAssignmentNotFound");
    }

    [Fact]
    public async Task End_NotEndable_ReturnsValidation()
    {
        var id = Guid.NewGuid();
        committees.End(id, Arg.Any<CancellationToken>()).ThrowsAsync(new CommitteeAssignmentNotEndableException(id));

        AssertFailure(await service.EndAsync(id, Ct), OperationErrorType.Validation, "CommitteeAssignmentNotEndable");
    }

    [Fact]
    public async Task UnexpectedException_Propagates()
    {
        committees.GetAssignments(default, default, Ct).ThrowsAsyncForAnyArgs(new InvalidOperationException("boom"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SearchAsync(null, false, Ct));
    }
}
