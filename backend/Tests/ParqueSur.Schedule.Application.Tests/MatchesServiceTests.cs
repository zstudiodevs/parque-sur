using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Schedule.Application.Jobs;
using ParqueSur.Schedule.Application.Notifications;
using ParqueSur.Schedule.Application.Services;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Schedule.Application.Tests;

public class MatchesServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly TestClock clock = new();
    private readonly IMatchesRepository matches = Substitute.For<IMatchesRepository>();
    private readonly IMembersDirectory members = Substitute.For<IMembersDirectory>();
    private readonly IUserDirectory users = Substitute.For<IUserDirectory>();
    private readonly ISportsCatalog catalog = Substitute.For<ISportsCatalog>();
    private readonly INotificationPublisher notifications = Substitute.For<INotificationPublisher>();
    private readonly IMatchesService service;
    private readonly MatchEnricher enricher;
    private readonly ScheduleNotifier notifier;

    // El club: un entrenador de Sub 14, Juana (con cuenta) y Lucía (menor sin cuenta de la titular Marta)
    private readonly Guid coachId = Guid.NewGuid();
    private readonly Guid committeeId = Guid.NewGuid();
    private readonly CategoryInfoDto category = new(Guid.NewGuid(), Guid.NewGuid(), "Hockey", "Sub 14", CategoryGender.Female, 13, 14, true);
    private readonly UserSummaryDto juanaUser = new(Guid.NewGuid(), "Juana", "Pérez", "juana@parquesur.test", new DateOnly(2012, 3, 1), Gender.Female);
    private readonly UserSummaryDto martaUser = new(Guid.NewGuid(), "Marta", "Gómez", "marta@parquesur.test", new DateOnly(1980, 3, 1), Gender.Female);
    private readonly MemberInfoDto juana;
    private readonly MemberInfoDto lucia;

    public MatchesServiceTests()
    {
        juana = new MemberInfoDto(Guid.NewGuid(), juanaUser.Id, juanaUser.Id, null, null, null, null);
        lucia = new MemberInfoDto(Guid.NewGuid(), null, martaUser.Id, "Lucía", "Gómez", new DateOnly(2013, 4, 10), Gender.Female);
        enricher = new MatchEnricher(members, users, catalog, clock.Club);
        notifier = new ScheduleNotifier(NullLogger<ScheduleNotifier>.Instance, notifications, clock.Club);
        service = new MatchesService(
            NullLogger<MatchesService>.Instance, matches, members, catalog, new ScheduleAccess(members, catalog), enricher, notifier, clock.Club);

        catalog.GetCategories(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<CategoryInfoDto>)[.. new[] { category }.Where(c => call.Arg<IEnumerable<Guid>>().Contains(c.Id))]);
        members.GetMembers(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<MemberInfoDto>)[.. new[] { juana, lucia }.Where(m => call.Arg<IEnumerable<Guid>>().Contains(m.MemberId))]);
        users.GetByIds(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<UserSummaryDto>)[.. new[] { juanaUser, martaUser }.Where(u => call.Arg<IEnumerable<Guid>>().Contains(u.Id))]);
        members.GetCurrentCoachRole(coachId, category.Id, Arg.Any<CancellationToken>()).Returns(CoachRole.HeadCoach);
        members.GetCurrentCoachCategoryIds(coachId, Arg.Any<CancellationToken>()).Returns([category.Id]);
        members.GetActivePlayerMemberIds(category.Id, Arg.Any<CancellationToken>()).Returns([juana.MemberId, lucia.MemberId]);
        members.GetManagedMemberIds(juanaUser.Id, Arg.Any<CancellationToken>()).Returns([juana.MemberId]);
        members.GetManagedMemberIds(martaUser.Id, Arg.Any<CancellationToken>()).Returns([lucia.MemberId]);
        members.GetManagedMemberIds(coachId, Arg.Any<CancellationToken>()).Returns([]);
        members.GetManagedMemberIds(committeeId, Arg.Any<CancellationToken>()).Returns([]);
        members.GetCurrentCommitteeSportIds(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
    }

    /// <summary>Sábado 03/10/2026 a las 15:00 en Argentina (18:00 UTC).</summary>
    private static readonly DateTime Saturday = new(2026, 10, 3, 18, 0, 0, DateTimeKind.Utc);

    private MatchDataDto Match(MatchStatus status = MatchStatus.Scheduled, DateTime? startsAt = null, params CallupDataDto[] callups) =>
        new(Guid.NewGuid(), category.SportId, category.Id, startsAt ?? Saturday, null, "Club Atlético", true, "Cancha 1", null,
            status, null, coachId, callups);

    private static CallupDataDto Called(MemberInfoDto member, CallupResponse response = CallupResponse.Pending) =>
        new(member.MemberId, response, null, null, null);

    private CreateMatchRequest Request(params Guid[] called) =>
        new(category.Id, Saturday, Saturday.AddHours(-1), "Club Atlético", true, "Cancha 1", null, called);

    private IReadOnlyList<NewNotification> Published() =>
        [.. notifications.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(INotificationPublisher.PublishAsync))
            .SelectMany(c => (IReadOnlyCollection<NewNotification>)c.GetArguments()[0]!)];

    private static T Success<T>(OperationResult<T> result)
    {
        Assert.True(result.IsSuccess, $"{result.ErrorCode}: {result.ErrorMessage}");
        return result.Value!;
    }

    private static void AssertFailure<T>(OperationResult<T> result, OperationErrorType type, string code)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal((type, code), (result.ErrorType, result.ErrorCode));
    }

    // --- Alta --------------------------------------------------------------------------------------

    [Fact]
    public async Task Create_ByCoach_SavesAndNotifiesEachCalledPlayerOrTheirHolder()
    {
        var created = Match(callups: [Called(juana), Called(lucia)]);
        matches.Create(category.SportId, category.Id, Arg.Any<MatchDetails>(), Arg.Any<IReadOnlyCollection<Guid>>(), coachId, Arg.Any<CancellationToken>())
            .Returns(created);

        var match = Success(await service.CreateAsync(coachId, false, Request(juana.MemberId, lucia.MemberId), Ct));

        Assert.Equal(("Hockey", "Sub 14", true, 2), (match.SportName, match.CategoryName, match.CanManage, match.PendingCount));
        Assert.Equal(["Gómez", "Pérez"], match.Callups.Select(c => c.LastName));
        var sent = Published();
        var toJuana = Assert.Single(sent, n => n.UserId == juanaUser.Id);
        Assert.Equal(
            (NotificationType.MatchCallup, "Te citaron: Sub 14 vs Club Atlético",
                "Hockey · de local · sábado 03/10 a las 15:00 en Cancha 1. Confirma si vas.", $"/matches/{created.Id}", true),
            (toJuana.Type, toJuana.Title, toJuana.Body, toJuana.Link, toJuana.SendEmail));
        Assert.Equal("Citaron a Lucía Gómez: Sub 14 vs Club Atlético", Assert.Single(sent, n => n.UserId == martaUser.Id).Title);
    }

    [Fact]
    public async Task Create_SendsTimesInUtc()
    {
        matches.Create(default, default, default!, default!, default, Ct).ReturnsForAnyArgs(Match());
        var local = new DateTime(2026, 10, 3, 15, 0, 0, DateTimeKind.Unspecified);

        await service.CreateAsync(coachId, false, Request() with { StartsAt = local, MeetAt = null }, Ct);

        await matches.Received(1).Create(category.SportId, category.Id,
            Arg.Is<MatchDetails>(d => d.StartsAt.Kind == DateTimeKind.Utc && d.StartsAt.Hour == 15), Arg.Any<IReadOnlyCollection<Guid>>(), coachId,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_NotCoach_ReturnsForbidden()
    {
        AssertFailure(await service.CreateAsync(juanaUser.Id, false, Request(), Ct), OperationErrorType.Forbidden, "NotMatchManager");
        await matches.DidNotReceiveWithAnyArgs().Create(default, default, default!, default!, default, Ct);
    }

    [Fact]
    public async Task Create_Admin_IsAllowed()
    {
        var adminId = Guid.NewGuid();
        matches.Create(default, default, default!, default!, default, Ct).ReturnsForAnyArgs(Match());

        Assert.True(Success(await service.CreateAsync(adminId, true, Request(), Ct)).CanManage);
    }

    [Fact]
    public async Task Create_ByCommitteeOfTheSport_IsAllowedForAnyCategory()
    {
        members.GetCurrentCommitteeSportIds(committeeId, Arg.Any<CancellationToken>()).Returns([category.SportId]);
        matches.Create(default, default, default!, default!, default, Ct).ReturnsForAnyArgs(Match());

        Assert.True(Success(await service.CreateAsync(committeeId, false, Request(), Ct)).CanManage);
    }

    [Fact]
    public async Task Create_ByCommitteeOfAnotherSport_ReturnsForbidden()
    {
        members.GetCurrentCommitteeSportIds(committeeId, Arg.Any<CancellationToken>()).Returns([Guid.NewGuid()]);

        AssertFailure(await service.CreateAsync(committeeId, false, Request(), Ct), OperationErrorType.Forbidden, "NotMatchManager");
        await matches.DidNotReceiveWithAnyArgs().Create(default, default, default!, default!, default, Ct);
    }

    [Fact]
    public async Task Create_CalledNotPlayer_ReturnsValidation()
    {
        AssertFailure(await service.CreateAsync(coachId, false, Request(Guid.NewGuid()), Ct), OperationErrorType.Validation, "CallupMemberNotPlayer");
        await matches.DidNotReceiveWithAnyArgs().Create(default, default, default!, default!, default, Ct);
    }

    [Fact]
    public async Task Create_UnknownOrInactiveCategory_Fails()
    {
        var unknown = Guid.NewGuid();
        members.GetCurrentCoachRole(coachId, unknown, Arg.Any<CancellationToken>()).Returns(CoachRole.HeadCoach);
        AssertFailure(await service.CreateAsync(coachId, false, Request() with { CategoryId = unknown }, Ct), OperationErrorType.NotFound, "MatchCategoryNotFound");

        var inactive = category with { Id = Guid.NewGuid(), IsAvailable = false };
        catalog.GetCategories(Arg.Is<IEnumerable<Guid>>(ids => ids.Contains(inactive.Id)), Arg.Any<CancellationToken>()).Returns([inactive]);
        AssertFailure(await service.CreateAsync(coachId, true, Request() with { CategoryId = inactive.Id }, Ct), OperationErrorType.Validation, "MatchCategoryNotAvailable");
    }

    // --- Lectura -----------------------------------------------------------------------------------

    [Fact]
    public async Task Get_ByHolderOfCalledMinor_CanRespondOnlyForHer()
    {
        var match = Match(callups: [Called(juana), Called(lucia)]);
        matches.Get(match.Id, Arg.Any<CancellationToken>()).Returns(match);

        var dto = Success(await service.GetAsync(martaUser.Id, false, match.Id, Ct));

        Assert.False(dto.CanManage);
        Assert.Equal([(juana.MemberId, false), (lucia.MemberId, true)], dto.Callups.Select(c => (c.MemberId, c.CanRespond)).OrderBy(c => c.CanRespond));
    }

    [Fact]
    public async Task Get_NotCalledNorCoach_ReturnsForbidden()
    {
        var match = Match(callups: [Called(juana)]);
        matches.Get(match.Id, Arg.Any<CancellationToken>()).Returns(match);

        AssertFailure(await service.GetAsync(martaUser.Id, false, match.Id, Ct), OperationErrorType.Forbidden, "MatchAccessDenied");
    }

    [Fact]
    public async Task Get_StartedOrCancelled_NobodyCanRespond()
    {
        var started = Match(startsAt: clock.UtcNow.AddMinutes(-5), callups: [Called(juana)]);
        var cancelled = Match(MatchStatus.Cancelled, callups: [Called(juana)]);
        matches.Get(started.Id, Arg.Any<CancellationToken>()).Returns(started);
        matches.Get(cancelled.Id, Arg.Any<CancellationToken>()).Returns(cancelled);

        var inStarted = Success(await service.GetAsync(juanaUser.Id, false, started.Id, Ct)).Callups[0];
        var inCancelled = Success(await service.GetAsync(juanaUser.Id, false, cancelled.Id, Ct)).Callups[0];

        // Sigue siendo suyo (se muestra lo que contestó), pero ya no se puede cambiar
        Assert.Equal((true, false), (inStarted.IsMine, inStarted.CanRespond));
        Assert.Equal((true, false), (inCancelled.IsMine, inCancelled.CanRespond));
    }

    [Fact]
    public async Task GetMyUpcoming_FromTheStartOfTheClubDay()
    {
        members.GetManagedMemberIds(coachId, Arg.Any<CancellationToken>()).Returns([juana.MemberId]);
        var coached = Match();
        var asPlayer = Match(callups: [Called(juana)]) with { CategoryId = Guid.NewGuid() };
        matches.GetUpcoming(default!, default!, default, Ct).ReturnsForAnyArgs([coached, asPlayer]);

        var upcoming = Success(await service.GetMyUpcomingAsync(coachId, false, Ct));

        Assert.Equal([true, false], upcoming.Select(m => m.CanManage));
        await matches.Received(1).GetUpcoming(
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Single() == juana.MemberId),
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Single() == category.Id),
            clock.Club.StartOfDayUtc(clock.Club.Today),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetMyUpcoming_ByCommittee_IncludesEveryCategoryOfTheSport()
    {
        var otherCategoryId = Guid.NewGuid();
        members.GetCurrentCommitteeSportIds(committeeId, Arg.Any<CancellationToken>()).Returns([category.SportId]);
        catalog.GetAllSports(Arg.Any<CancellationToken>()).Returns([
            new SportCatalogDto(category.SportId, "Hockey", true, [
                new CategoryCatalogDto(category.Id, "Sub 14", CategoryGender.Female, 13, 14, true),
                new CategoryCatalogDto(otherCategoryId, "Primera", CategoryGender.Female, 18, null, false)]),
            new SportCatalogDto(Guid.NewGuid(), "Fútbol", true, [
                new CategoryCatalogDto(Guid.NewGuid(), "Primera", CategoryGender.Male, 18, null, true)])]);
        matches.GetUpcoming(default!, default!, default, Ct).ReturnsForAnyArgs([Match()]);

        var upcoming = Success(await service.GetMyUpcomingAsync(committeeId, false, Ct));

        Assert.True(Assert.Single(upcoming).CanManage);
        await matches.Received(1).GetUpcoming(
            Arg.Any<IReadOnlyCollection<Guid>>(),
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Count == 2 && ids.Contains(category.Id) && ids.Contains(otherCategoryId)),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByCategory_NotCoach_ReturnsForbidden() =>
        AssertFailure(await service.GetByCategoryAsync(juanaUser.Id, false, category.Id, false, Ct), OperationErrorType.Forbidden, "NotMatchManager");

    // --- Cambios -----------------------------------------------------------------------------------

    [Fact]
    public async Task SetCallups_NotifiesAddedAndRemovedOnly()
    {
        var tomas = new MemberInfoDto(Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null);
        members.GetMembers(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<MemberInfoDto>)[.. new[] { juana, lucia, tomas }.Where(m => call.Arg<IEnumerable<Guid>>().Contains(m.MemberId))]);
        var before = Match(callups: [Called(juana), Called(tomas)]);
        matches.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        matches.SetCallups(before.Id, Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(before with { Callups = [Called(juana), Called(lucia)] });

        // Tomás dejó de jugar en la categoría: igual se lo puede sacar de la citación
        Success(await service.SetCallupsAsync(coachId, false, before.Id, new SetCallupsRequest([juana.MemberId, lucia.MemberId]), Ct));

        var sent = Published();
        Assert.Equal(2, sent.Count);
        Assert.Equal(NotificationType.MatchCallup, Assert.Single(sent, n => n.UserId == martaUser.Id).Type);
        Assert.Equal("Ya no estás citado: Sub 14 vs Club Atlético", Assert.Single(sent, n => n.UserId == tomas.UserId).Title);
    }

    [Fact]
    public async Task SetCallups_AddingNonPlayer_ReturnsValidation()
    {
        var before = Match(callups: [Called(juana)]);
        matches.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);

        var result = await service.SetCallupsAsync(coachId, false, before.Id, new SetCallupsRequest([juana.MemberId, Guid.NewGuid()]), Ct);

        AssertFailure(result, OperationErrorType.Validation, "CallupMemberNotPlayer");
    }

    [Fact]
    public async Task Update_NewTime_NotifiesCalled_NotesOnly_DoesNot()
    {
        var before = Match(callups: [Called(juana)]);
        matches.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        matches.Update(before.Id, Arg.Any<MatchDetails>(), Arg.Any<CancellationToken>())
            .Returns(before with { Notes = "Traer agua" }, before with { StartsAt = Saturday.AddHours(2) });
        var request = new UpdateMatchRequest(Saturday, null, "Club Atlético", true, "Cancha 1", "Traer agua");

        Success(await service.UpdateAsync(coachId, false, before.Id, request, Ct));
        Assert.Empty(Published());

        Success(await service.UpdateAsync(coachId, false, before.Id, request with { StartsAt = Saturday.AddHours(2) }, Ct));
        var changed = Assert.Single(Published());
        Assert.Equal(
            (juanaUser.Id, NotificationType.MatchChanged, "Hockey · de local · ahora es el sábado 03/10 a las 17:00 en Cancha 1."),
            (changed.UserId, changed.Type, changed.Body));
    }

    [Fact]
    public async Task Cancel_NotifiesEveryoneCalled()
    {
        var before = Match(callups: [Called(juana), Called(lucia)]);
        matches.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        matches.Cancel(before.Id, Arg.Any<CancellationToken>()).Returns(before with { Status = MatchStatus.Cancelled });

        Assert.Equal(MatchStatus.Cancelled, Success(await service.CancelAsync(coachId, false, before.Id, Ct)).Status);

        Assert.Equal(new[] { juanaUser.Id, martaUser.Id }.Order(), Published().Select(n => n.UserId).Order());
        Assert.All(Published(), n => Assert.Equal("Se suspendió el partido: Sub 14 vs Club Atlético", n.Title));
    }

    // --- Respuestas --------------------------------------------------------------------------------

    [Fact]
    public async Task Respond_ByHolderForMinor_IsSaved()
    {
        var match = Match(callups: [Called(lucia, CallupResponse.Declined)]);
        matches.Respond(match.Id, lucia.MemberId, CallupResponse.Declined, "Está enferma", martaUser.Id, Arg.Any<CancellationToken>()).Returns(match);

        var dto = Success(await service.RespondAsync(martaUser.Id, false, match.Id, lucia.MemberId,
            new RespondCallupRequest(CallupResponse.Declined, "Está enferma"), Ct));

        Assert.Equal(1, dto.DeclinedCount);
        Assert.Empty(Published());
    }

    [Fact]
    public async Task Respond_ForSomeoneElse_ReturnsForbidden()
    {
        var result = await service.RespondAsync(juanaUser.Id, false, Guid.NewGuid(), lucia.MemberId,
            new RespondCallupRequest(CallupResponse.Confirmed, null), Ct);

        AssertFailure(result, OperationErrorType.Forbidden, "CannotRespondCallup");
        await matches.DidNotReceiveWithAnyArgs().Respond(default, default, default, default, default, Ct);
    }

    // --- Recordatorios -----------------------------------------------------------------------------

    private MatchRemindersJob RemindersJob() => new(matches, enricher, notifier, clock.Club);

    [Fact]
    public async Task Reminders_After6pm_RemindTomorrowsMatchesToWhoeverIsNotOut()
    {
        // Viernes 02/10 a las 18:30 en el club: se recuerdan los partidos del sábado
        clock.SetUtcNow(new DateTime(2026, 10, 2, 21, 30, 0, DateTimeKind.Utc));
        var match = Match(callups: [Called(juana), Called(lucia, CallupResponse.Declined)]);
        matches.GetDueForReminder(default, default, Ct).ReturnsForAnyArgs([match]);

        Assert.Equal(1, await RemindersJob().RunAsync(Ct));

        await matches.Received(1).GetDueForReminder(
            Arg.Any<DateTime>(), clock.Club.StartOfDayUtc(new DateOnly(2026, 10, 4)), Arg.Any<CancellationToken>());
        var reminder = Assert.Single(Published());
        Assert.Equal(
            (juanaUser.Id, NotificationType.MatchReminder, "Mañana: Sub 14 vs Club Atlético",
                "Hockey · de local · sábado 03/10 a las 15:00 en Cancha 1. Falta confirmar la asistencia."),
            (reminder.UserId, reminder.Type, reminder.Title, reminder.Body));
        await matches.Received(1).MarkReminded(match.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reminders_Before6pm_OnlyTodaysMatches()
    {
        // Sábado 03/10 a las 09:00 en el club: el partido de hoy que no se recordó (p. ej. programado anoche)
        clock.SetUtcNow(new DateTime(2026, 10, 3, 12, 0, 0, DateTimeKind.Utc));
        var match = Match(callups: [Called(lucia, CallupResponse.Confirmed)]);
        matches.GetDueForReminder(default, default, Ct).ReturnsForAnyArgs([match]);

        await RemindersJob().RunAsync(Ct);

        await matches.Received(1).GetDueForReminder(
            Arg.Any<DateTime>(), clock.Club.StartOfDayUtc(new DateOnly(2026, 10, 4)), Arg.Any<CancellationToken>());
        var reminder = Assert.Single(Published());
        Assert.Equal((martaUser.Id, "Hoy juega Lucía Gómez: Sub 14 vs Club Atlético"), (reminder.UserId, reminder.Title));
        Assert.DoesNotContain("Falta confirmar", reminder.Body);
    }

    [Fact]
    public async Task Reminders_NothingDue_DoesNothing()
    {
        matches.GetDueForReminder(default, default, Ct).ReturnsForAnyArgs([]);

        Assert.Equal(0, await RemindersJob().RunAsync(Ct));

        Assert.Empty(Published());
        await matches.DidNotReceiveWithAnyArgs().MarkReminded(default, Ct);
    }

    [Fact]
    public async Task PublisherFails_OperationStillSucceeds()
    {
        matches.Create(default, default, default!, default!, default, Ct).ReturnsForAnyArgs(Match(callups: [Called(juana)]));
        notifications.PublishAsync(default!, Ct).ThrowsAsyncForAnyArgs(new InvalidOperationException("caído"));

        Success(await service.CreateAsync(coachId, false, Request(juana.MemberId), Ct));
    }

    [Fact]
    public async Task UnexpectedException_Propagates()
    {
        members.GetManagedMemberIds(juanaUser.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Sin conexión"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetMyUpcomingAsync(juanaUser.Id, false, Ct));
    }
}
