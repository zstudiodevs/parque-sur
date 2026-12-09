using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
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

public class SportEventsServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    /// <summary>Sábado 03/10/2026 a las 15:00 en Argentina (18:00 UTC).</summary>
    private static readonly DateTime Saturday = new(2026, 10, 3, 18, 0, 0, DateTimeKind.Utc);

    private readonly TestClock clock = new();
    private readonly ISportEventsRepository events = Substitute.For<ISportEventsRepository>();
    private readonly IMembersDirectory members = Substitute.For<IMembersDirectory>();
    private readonly IUserDirectory users = Substitute.For<IUserDirectory>();
    private readonly ISportsCatalog catalog = Substitute.For<ISportsCatalog>();
    private readonly INotificationPublisher notifications = Substitute.For<INotificationPublisher>();
    private readonly ISportEventsService service;

    // Hockey: Sub 14 (Juana con cuenta y Lucía, menor sin cuenta de Marta) y Primera (Ana); la subcomisión y un entrenador
    private readonly Guid hockeyId = Guid.NewGuid();
    private readonly Guid sub14 = Guid.NewGuid();
    private readonly Guid primera = Guid.NewGuid();
    private readonly Guid veteranas = Guid.NewGuid();
    private readonly Guid committeeId = Guid.NewGuid();
    private readonly Guid coachId = Guid.NewGuid();
    private readonly UserSummaryDto juanaUser = new(Guid.NewGuid(), "Juana", "Pérez", "juana@parquesur.test", new DateOnly(2012, 3, 1), Gender.Female);
    private readonly UserSummaryDto martaUser = new(Guid.NewGuid(), "Marta", "Gómez", "marta@parquesur.test", new DateOnly(1980, 3, 1), Gender.Female);
    private readonly UserSummaryDto anaUser = new(Guid.NewGuid(), "Ana", "Álvarez", "ana@parquesur.test", new DateOnly(1995, 3, 1), Gender.Female);
    private readonly MemberInfoDto juana;
    private readonly MemberInfoDto lucia;
    private readonly MemberInfoDto ana;

    public SportEventsServiceTests()
    {
        juana = new MemberInfoDto(Guid.NewGuid(), juanaUser.Id, juanaUser.Id, null, null, null, null);
        lucia = new MemberInfoDto(Guid.NewGuid(), null, martaUser.Id, "Lucía", "Gómez", new DateOnly(2013, 4, 10), Gender.Female);
        ana = new MemberInfoDto(Guid.NewGuid(), anaUser.Id, anaUser.Id, null, null, null, null);
        service = new SportEventsService(
            NullLogger<SportEventsService>.Instance, events, members, users, catalog,
            new ScheduleNotifier(NullLogger<ScheduleNotifier>.Instance, notifications, clock.Club), clock.Club);

        catalog.GetAllSports(Arg.Any<CancellationToken>()).Returns([
            new SportCatalogDto(hockeyId, "Hockey", true, [
                new CategoryCatalogDto(sub14, "Sub 14", CategoryGender.Female, 13, 14, true),
                new CategoryCatalogDto(primera, "Primera", CategoryGender.Female, 18, null, true),
                new CategoryCatalogDto(veteranas, "Veteranas", CategoryGender.Female, 35, null, false)]),
        ]);
        catalog.GetCategories(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<CategoryInfoDto>)[.. new[]
                {
                    new CategoryInfoDto(sub14, hockeyId, "Hockey", "Sub 14", CategoryGender.Female, 13, 14, true),
                    new CategoryInfoDto(primera, hockeyId, "Hockey", "Primera", CategoryGender.Female, 18, null, true),
                }.Where(c => call.Arg<IEnumerable<Guid>>().Contains(c.Id))]);
        members.GetMembers(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<MemberInfoDto>)[.. new[] { juana, lucia, ana }.Where(m => call.Arg<IEnumerable<Guid>>().Contains(m.MemberId))]);
        users.GetByIds(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<UserSummaryDto>)[.. new[] { juanaUser, martaUser, anaUser }.Where(u => call.Arg<IEnumerable<Guid>>().Contains(u.Id))]);
        members.GetActivePlayerMemberIds(sub14, Arg.Any<CancellationToken>()).Returns([juana.MemberId, lucia.MemberId]);
        members.GetActivePlayerMemberIds(primera, Arg.Any<CancellationToken>()).Returns([ana.MemberId]);
        members.GetActivePlayerMemberIds(veteranas, Arg.Any<CancellationToken>()).Returns([]);
        members.GetManagedMemberIds(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
        members.GetManagedMemberIds(juanaUser.Id, Arg.Any<CancellationToken>()).Returns([juana.MemberId]);
        members.GetManagedMemberIds(martaUser.Id, Arg.Any<CancellationToken>()).Returns([lucia.MemberId]);
        members.GetManagedMemberIds(anaUser.Id, Arg.Any<CancellationToken>()).Returns([ana.MemberId]);
        members.GetCurrentCommitteeSportIds(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
        members.GetCurrentCommitteeSportIds(committeeId, Arg.Any<CancellationToken>()).Returns([hockeyId]);
        members.GetCurrentCoachRole(coachId, Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(CoachRole.HeadCoach);
        members.GetActiveCategories(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<MemberCategoryDto>)[.. new[]
                {
                    new MemberCategoryDto(juana.MemberId, sub14),
                    new MemberCategoryDto(lucia.MemberId, sub14),
                    new MemberCategoryDto(ana.MemberId, primera),
                }.Where(m => call.Arg<IEnumerable<Guid>>().Contains(m.MemberId))]);
    }

    private SportEventDataDto Event(
        SportEventStatus status = SportEventStatus.Scheduled, DateTime? startsAt = null, Guid[]? categories = null,
        params SportEventResponseDataDto[] responses) =>
        new(Guid.NewGuid(), hockeyId, categories ?? [], "Torneo de verano", null, startsAt ?? Saturday, null, "Club Náutico",
            status, null, committeeId, responses);

    private SportEventResponseDataDto Response(MemberInfoDto member, CallupResponse response) =>
        new(member.MemberId, response, clock.Club.UtcNow, member.UserId ?? member.HolderUserId!.Value);

    private CreateSportEventRequest Request(params Guid[] categories) =>
        new(hockeyId, categories, "Torneo de verano", null, Saturday, Saturday.AddHours(4), "Club Náutico");

    private UpdateSportEventRequest Update(SportEventDataDto data) =>
        new(data.CategoryIds, data.Title, data.Description, data.StartsAt, data.EndsAt, data.Location);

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
    public async Task Create_ByCommittee_ForTheWholeSport_NotifiesEveryPlayerOrTheirHolder()
    {
        var created = Event() with { EndsAt = Saturday.AddHours(4) };
        events.Create(hockeyId, Arg.Any<SportEventDetails>(), committeeId, Arg.Any<CancellationToken>()).Returns(created);

        var dto = Success(await service.CreateAsync(committeeId, false, Request(), Ct));

        Assert.Equal(("Hockey", true, 3, 0, 3, 3), (dto.SportName, dto.CanManage, dto.InvitedCount, dto.GoingCount, dto.NotGoingCount, dto.NoResponseCount));
        Assert.Equal(["Álvarez", "Gómez", "Pérez"], dto.Attendees.Select(a => a.LastName));
        Assert.Equal("Primera", dto.Attendees[0].CategoryName);
        var sent = Published();
        Assert.Equal(new[] { juanaUser.Id, martaUser.Id, anaUser.Id }.Order(), sent.Select(n => n.UserId).Order());
        var toJuana = sent.Single(n => n.UserId == juanaUser.Id);
        Assert.Equal(
            (NotificationType.SportEventCreated, "Nuevo evento de Hockey: Torneo de verano",
                "Hockey · sábado 03/10 a las 15:00 hasta las 19:00 en Club Náutico. Confirma si vas.", $"/events/{created.Id}", true),
            (toJuana.Type, toJuana.Title, toJuana.Body, toJuana.Link, toJuana.SendEmail));
    }

    [Fact]
    public async Task Create_ForSomeCategories_OnlyTheirPlayersAreInvited()
    {
        var created = Event(categories: [primera]);
        events.Create(default, default!, default, Ct).ReturnsForAnyArgs(created);

        var dto = Success(await service.CreateAsync(Guid.NewGuid(), true, Request(primera), Ct));

        Assert.Equal((1, "Primera"), (dto.InvitedCount, Assert.Single(dto.Categories).Name));
        var sent = Assert.Single(Published());
        Assert.Equal((anaUser.Id, "Hockey (Primera) · sábado 03/10 a las 15:00 en Club Náutico. Confirma si vas."), (sent.UserId, sent.Body));
        await events.Received(1).Create(hockeyId, Arg.Is<SportEventDetails>(d => d.CategoryIds.SequenceEqual(new[] { primera })),
            Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_DoesNotNotifyTheActor()
    {
        members.GetCurrentCommitteeSportIds(anaUser.Id, Arg.Any<CancellationToken>()).Returns([hockeyId]);
        events.Create(default, default!, default, Ct).ReturnsForAnyArgs(Event(categories: [primera]));

        Success(await service.CreateAsync(anaUser.Id, false, Request(primera), Ct));

        Assert.Empty(Published());
    }

    [Fact]
    public async Task Create_Coach_ReturnsForbidden()
    {
        AssertFailure(await service.CreateAsync(coachId, false, Request(), Ct), OperationErrorType.Forbidden, "NotEventManager");
        await events.DidNotReceiveWithAnyArgs().Create(default, default!, default, Ct);
    }

    [Fact]
    public async Task Create_OtherSportCommittee_ReturnsForbidden()
    {
        members.GetCurrentCommitteeSportIds(coachId, Arg.Any<CancellationToken>()).Returns([Guid.NewGuid()]);

        AssertFailure(await service.CreateAsync(coachId, false, Request(), Ct), OperationErrorType.Forbidden, "NotEventManager");
    }

    [Fact]
    public async Task Create_UnknownSport_ReturnsNotFound() =>
        AssertFailure(await service.CreateAsync(Guid.NewGuid(), true, Request() with { SportId = Guid.NewGuid() }, Ct),
            OperationErrorType.NotFound, "SportEventSportNotFound");

    [Fact]
    public async Task Create_InactiveSport_ReturnsValidation()
    {
        catalog.GetAllSports(Arg.Any<CancellationToken>()).Returns([new SportCatalogDto(hockeyId, "Hockey", false, [])]);

        AssertFailure(await service.CreateAsync(committeeId, false, Request(), Ct), OperationErrorType.Validation, "SportEventSportNotAvailable");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Create_CategoryInactiveOrOfAnotherSport_ReturnsValidation(bool inactive)
    {
        AssertFailure(
            await service.CreateAsync(committeeId, false, Request(inactive ? veteranas : Guid.NewGuid()), Ct),
            OperationErrorType.Validation, "SportEventCategoryNotAvailable");
        await events.DidNotReceiveWithAnyArgs().Create(default, default!, default, Ct);
    }

    [Fact]
    public async Task Create_SendsTimesInUtc()
    {
        events.Create(default, default!, default, Ct).ReturnsForAnyArgs(Event());
        var local = new DateTime(2026, 10, 3, 15, 0, 0, DateTimeKind.Unspecified);

        await service.CreateAsync(committeeId, false, Request() with { StartsAt = local, EndsAt = null }, Ct);

        await events.Received(1).Create(hockeyId, Arg.Is<SportEventDetails>(d => d.StartsAt.Kind == DateTimeKind.Utc && d.StartsAt.Hour == 15),
            committeeId, Arg.Any<CancellationToken>());
    }

    // --- Edición y suspensión ----------------------------------------------------------------------

    [Fact]
    public async Task Update_NewCategoryPlayersGetTheInvitation_TheOthersTheChange()
    {
        var before = Event(categories: [sub14]);
        var after = before with { CategoryIds = [sub14, primera], StartsAt = Saturday.AddDays(1) };
        events.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        events.Update(before.Id, Arg.Any<SportEventDetails>(), Arg.Any<CancellationToken>()).Returns(after);

        Success(await service.UpdateAsync(committeeId, false, before.Id, Update(after), Ct));

        var sent = Published();
        Assert.Equal(NotificationType.SportEventCreated, sent.Single(n => n.UserId == anaUser.Id).Type);
        var toJuana = sent.Single(n => n.UserId == juanaUser.Id);
        Assert.Equal((NotificationType.SportEventChanged, "Cambió el evento: Torneo de verano", "Hockey · ahora es el domingo 04/10 a las 15:00 en Club Náutico."),
            (toJuana.Type, toJuana.Title, toJuana.Body));
        Assert.Contains(sent, n => n.UserId == martaUser.Id && n.Type == NotificationType.SportEventChanged);
    }

    [Fact]
    public async Task Update_OnlyDescription_DoesNotNotify()
    {
        var before = Event();
        events.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        events.Update(before.Id, Arg.Any<SportEventDetails>(), Arg.Any<CancellationToken>()).Returns(before with { Description = "Otra" });

        Success(await service.UpdateAsync(committeeId, false, before.Id, Update(before) with { Description = "Otra" }, Ct));

        Assert.Empty(Published());
    }

    [Fact]
    public async Task Update_NotManager_ReturnsForbidden()
    {
        var before = Event();
        events.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);

        AssertFailure(await service.UpdateAsync(juanaUser.Id, false, before.Id, Update(before), Ct), OperationErrorType.Forbidden, "NotEventManager");
        await events.DidNotReceiveWithAnyArgs().Update(default, default!, Ct);
    }

    [Fact]
    public async Task Cancel_NotifiesTheInvited()
    {
        var before = Event(categories: [sub14]);
        events.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        events.Cancel(before.Id, Arg.Any<CancellationToken>()).Returns(before with { Status = SportEventStatus.Cancelled });

        var dto = Success(await service.CancelAsync(committeeId, false, before.Id, Ct));

        Assert.Equal(SportEventStatus.Cancelled, dto.Status);
        var sent = Published();
        Assert.Equal(new[] { juanaUser.Id, martaUser.Id }.Order(), sent.Select(n => n.UserId).Order());
        Assert.All(sent, n => Assert.Equal(("Se suspendió el evento: Torneo de verano", "Hockey · era el sábado 03/10 a las 15:00."), (n.Title, n.Body)));
    }

    // --- Lectura -----------------------------------------------------------------------------------

    [Fact]
    public async Task Get_Invited_SeesOnlyTheirOwnAttendees_AndTheTotals()
    {
        var sportEvent = Event(responses: [Response(juana, CallupResponse.Confirmed), Response(ana, CallupResponse.Declined)]);
        events.Get(sportEvent.Id, Arg.Any<CancellationToken>()).Returns(sportEvent);

        var dto = Success(await service.GetAsync(martaUser.Id, false, sportEvent.Id, Ct));

        // Sin respuesta cuenta como que no va
        Assert.Equal((false, 3, 1, 2, 1), (dto.CanManage, dto.InvitedCount, dto.GoingCount, dto.NotGoingCount, dto.NoResponseCount));
        var lucy = Assert.Single(dto.Attendees);
        Assert.Equal(("Lucía", "Sub 14", CallupResponse.Pending, true, true), (lucy.FirstName, lucy.CategoryName, lucy.Response, lucy.IsMine, lucy.CanRespond));
    }

    [Fact]
    public async Task Get_NotInvitedNorManager_ReturnsForbidden()
    {
        var sportEvent = Event(categories: [sub14]);
        events.Get(sportEvent.Id, Arg.Any<CancellationToken>()).Returns(sportEvent);

        AssertFailure(await service.GetAsync(anaUser.Id, false, sportEvent.Id, Ct), OperationErrorType.Forbidden, "SportEventAccessDenied");
    }

    [Fact]
    public async Task Get_Admin_SeesEveryAttendee()
    {
        var sportEvent = Event(responses: [Response(juana, CallupResponse.Confirmed)]);
        events.Get(sportEvent.Id, Arg.Any<CancellationToken>()).Returns(sportEvent);

        var dto = Success(await service.GetAsync(Guid.NewGuid(), true, sportEvent.Id, Ct));

        Assert.True(dto.CanManage);
        Assert.Equal([CallupResponse.Pending, CallupResponse.Pending, CallupResponse.Confirmed], dto.Attendees.Select(a => a.Response));
        Assert.All(dto.Attendees, a => Assert.False(a.CanRespond));
    }

    [Fact]
    public async Task Get_Started_CannotRespond()
    {
        var sportEvent = Event(startsAt: clock.Club.UtcNow.AddMinutes(-5));
        events.Get(sportEvent.Id, Arg.Any<CancellationToken>()).Returns(sportEvent);

        var dto = Success(await service.GetAsync(juanaUser.Id, false, sportEvent.Id, Ct));

        Assert.False(Assert.Single(dto.Attendees).CanRespond);
    }

    [Fact]
    public async Task GetMyUpcoming_PassesCommitteeSportsAndThePlayersCategories()
    {
        events.GetUpcoming(default!, default!, default, Ct).ReturnsForAnyArgs([Event()]);

        var result = Success(await service.GetMyUpcomingAsync(martaUser.Id, false, Ct));

        Assert.False(Assert.Single(result).CanManage);
        var call = events.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(ISportEventsRepository.GetUpcoming));
        Assert.Empty((IReadOnlyCollection<Guid>)call.GetArguments()[0]!);
        Assert.Equal([(hockeyId, sub14)], (IReadOnlyCollection<(Guid, Guid)>)call.GetArguments()[1]!);
        Assert.Equal(clock.Club.StartOfDayUtc(clock.Club.Today), call.GetArguments()[2]);
    }

    [Fact]
    public async Task GetMyUpcoming_Committee_CanManage()
    {
        events.GetUpcoming(default!, default!, default, Ct).ReturnsForAnyArgs([Event()]);

        Assert.True(Assert.Single(Success(await service.GetMyUpcomingAsync(committeeId, false, Ct))).CanManage);
        await events.Received(1).GetUpcoming(
            Arg.Is<IReadOnlyCollection<Guid>>(s => s.SequenceEqual(new[] { hockeyId })), Arg.Any<IReadOnlyCollection<(Guid, Guid)>>(),
            Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetBySport_NotManager_ReturnsForbidden() =>
        AssertFailure(await service.GetBySportAsync(coachId, false, hockeyId, false, Ct), OperationErrorType.Forbidden, "NotEventManager");

    [Fact]
    public async Task GetBySport_IncludePast_AsksFromTheBeginning()
    {
        events.GetBySport(hockeyId, null, Arg.Any<CancellationToken>()).Returns([Event()]);

        Assert.Single(Success(await service.GetBySportAsync(committeeId, false, hockeyId, true, Ct)));
    }

    // --- Respuestas --------------------------------------------------------------------------------

    [Fact]
    public async Task Respond_HolderForTheirChild_Saves()
    {
        var sportEvent = Event();
        events.Get(sportEvent.Id, Arg.Any<CancellationToken>()).Returns(sportEvent);
        events.Respond(sportEvent.Id, lucia.MemberId, CallupResponse.Confirmed, martaUser.Id, Arg.Any<CancellationToken>())
            .Returns(sportEvent with { Responses = [Response(lucia, CallupResponse.Confirmed)] });

        var dto = Success(await service.RespondAsync(martaUser.Id, false, sportEvent.Id, lucia.MemberId, new(CallupResponse.Confirmed), Ct));

        Assert.Equal((1, CallupResponse.Confirmed), (dto.GoingCount, Assert.Single(dto.Attendees).Response));
    }

    [Fact]
    public async Task Respond_ForSomeoneElse_ReturnsForbidden()
    {
        AssertFailure(
            await service.RespondAsync(juanaUser.Id, false, Guid.NewGuid(), lucia.MemberId, new(CallupResponse.Confirmed), Ct),
            OperationErrorType.Forbidden, "CannotRespondSportEvent");
        await events.DidNotReceiveWithAnyArgs().Respond(default, default, default, default, Ct);
    }

    [Fact]
    public async Task Respond_NotInvited_ReturnsValidation()
    {
        var sportEvent = Event(categories: [sub14]);
        events.Get(sportEvent.Id, Arg.Any<CancellationToken>()).Returns(sportEvent);

        AssertFailure(
            await service.RespondAsync(anaUser.Id, false, sportEvent.Id, ana.MemberId, new(CallupResponse.Confirmed), Ct),
            OperationErrorType.Validation, "SportEventMemberNotInvited");
    }

    [Fact]
    public async Task UnexpectedException_Propagates()
    {
        events.Get(default, Ct).ThrowsAsyncForAnyArgs(new InvalidOperationException("boom"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetAsync(juanaUser.Id, false, Guid.NewGuid(), Ct));
    }
}
