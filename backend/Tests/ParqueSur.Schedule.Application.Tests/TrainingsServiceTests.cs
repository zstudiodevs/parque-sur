using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Schedule.Application.Notifications;
using ParqueSur.Schedule.Application.Services;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Schedule.Application.Tests;

public class TrainingsServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    /// <summary>El reloj de los tests arranca el domingo 27/09/2026: el martes que viene es el 29.</summary>
    private static readonly DateOnly Tuesday = new(2026, 9, 29);

    private readonly TestClock clock = new();
    private readonly ITrainingsRepository trainings = Substitute.For<ITrainingsRepository>();
    private readonly IMembersDirectory members = Substitute.For<IMembersDirectory>();
    private readonly IUserDirectory users = Substitute.For<IUserDirectory>();
    private readonly ISportsCatalog catalog = Substitute.For<ISportsCatalog>();
    private readonly INotificationPublisher notifications = Substitute.For<INotificationPublisher>();
    private readonly ITrainingsService service;

    // Un entrenador de Sub 14; Juana (con cuenta) juega en Sub 14 y Lucía (menor sin cuenta de Marta) en Sub 10
    private readonly Guid coachId = Guid.NewGuid();
    private readonly CategoryInfoDto sub14 = new(Guid.NewGuid(), Guid.NewGuid(), "Hockey", "Sub 14", CategoryGender.Female, 13, 14, true);
    private readonly CategoryInfoDto sub10 = new(Guid.NewGuid(), Guid.NewGuid(), "Hockey", "Sub 10", CategoryGender.Mixed, null, 10, true);
    private readonly UserSummaryDto juanaUser = new(Guid.NewGuid(), "Juana", "Pérez", "juana@parquesur.test", new DateOnly(2012, 3, 1), Gender.Female);
    private readonly UserSummaryDto martaUser = new(Guid.NewGuid(), "Marta", "Gómez", "marta@parquesur.test", new DateOnly(1980, 3, 1), Gender.Female);
    private readonly MemberInfoDto juana;
    private readonly MemberInfoDto lucia;

    public TrainingsServiceTests()
    {
        juana = new MemberInfoDto(Guid.NewGuid(), juanaUser.Id, juanaUser.Id, null, null, null, null);
        lucia = new MemberInfoDto(Guid.NewGuid(), null, martaUser.Id, "Lucía", "Gómez", new DateOnly(2017, 4, 10), Gender.Female);
        service = new TrainingsService(
            NullLogger<TrainingsService>.Instance, trainings, members, users, catalog, new ScheduleAccess(members, catalog),
            new ScheduleNotifier(NullLogger<ScheduleNotifier>.Instance, notifications, clock.Club), clock.Club);

        catalog.GetCategories(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<CategoryInfoDto>)[.. new[] { sub14, sub10 }.Where(c => call.Arg<IEnumerable<Guid>>().Contains(c.Id))]);
        members.GetMembers(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<MemberInfoDto>)[.. new[] { juana, lucia }.Where(m => call.Arg<IEnumerable<Guid>>().Contains(m.MemberId))]);
        users.GetByIds(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<UserSummaryDto>)[.. new[] { juanaUser, martaUser }.Where(u => call.Arg<IEnumerable<Guid>>().Contains(u.Id))]);
        members.GetCurrentCoachRole(coachId, sub14.Id, Arg.Any<CancellationToken>()).Returns(CoachRole.HeadCoach);
        members.GetCurrentCoachCategoryIds(coachId, Arg.Any<CancellationToken>()).Returns([sub14.Id]);
        members.GetManagedMemberIds(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
        members.GetCurrentCommitteeSportIds(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
        members.GetActiveCategories(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        members.GetActivePlayerMemberIds(sub14.Id, Arg.Any<CancellationToken>()).Returns([juana.MemberId, lucia.MemberId]);
    }

    private TrainingSlotDataDto Slot(CategoryInfoDto category, DayOfWeek day = DayOfWeek.Tuesday, params TrainingCancellationDto[] cancellations) =>
        new(Guid.NewGuid(), category.SportId, category.Id, day, new TimeOnly(18, 0), new TimeOnly(19, 30), "Cancha 2", cancellations);

    private IReadOnlyList<NewNotification> Published() =>
        [.. notifications.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(INotificationPublisher.PublishAsync))
            .SelectMany(c => (IReadOnlyCollection<NewNotification>)c.GetArguments()[0]!)];

    private static T Success<T>(OperationResult<T> result)
    {
        Assert.True(result.IsSuccess, $"{result.ErrorCode}: {result.ErrorMessage}");
        return result.Value!;
    }

    // --- Agenda ------------------------------------------------------------------------------------

    [Fact]
    public async Task GetMyUpcoming_CoachedAndPlayedCategories_WithDatesAndWhoPlays()
    {
        // Marta es titular de Lucía (Sub 10) y además entrena Sub 14
        members.GetCurrentCoachCategoryIds(martaUser.Id, Arg.Any<CancellationToken>()).Returns([sub14.Id]);
        members.GetManagedMemberIds(martaUser.Id, Arg.Any<CancellationToken>()).Returns([lucia.MemberId]);
        members.GetActiveCategories(Arg.Is<IEnumerable<Guid>>(ids => ids.Contains(lucia.MemberId)), Arg.Any<CancellationToken>())
            .Returns([new MemberCategoryDto(lucia.MemberId, sub10.Id)]);
        var coached = Slot(sub14, DayOfWeek.Tuesday, new TrainingCancellationDto(Tuesday, "Lluvia"));
        var played = Slot(sub10, DayOfWeek.Monday);
        trainings.GetByCategories(default!, Ct).ReturnsForAnyArgs([coached, played]);

        var week = Success(await service.GetMyUpcomingAsync(martaUser.Id, false, 7, Ct));

        // Lunes 28 (Sub 10, juega Lucía) y martes 29 (Sub 14, suspendido: lo entrena)
        Assert.Equal(
            [(new DateOnly(2026, 9, 28), "Sub 10", false, false, "Lucía Gómez"), (Tuesday, "Sub 14", true, true, "")],
            week.Select(o => (o.Date, o.CategoryName, o.IsCancelled, o.CanManage, string.Join(", ", o.Players))));
        Assert.Equal("Lluvia", week[1].CancelReason);
        await trainings.Received(1).GetByCategories(
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Count == 2 && ids.Contains(sub14.Id) && ids.Contains(sub10.Id)), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetMyUpcoming_TwoWeeks_RepeatsTheSlot()
    {
        trainings.GetByCategories(default!, Ct).ReturnsForAnyArgs([Slot(sub14)]);

        var twoWeeks = Success(await service.GetMyUpcomingAsync(coachId, false, 14, Ct));

        Assert.Equal([Tuesday, Tuesday.AddDays(7)], twoWeeks.Select(o => o.Date));
    }

    // --- Gestión -----------------------------------------------------------------------------------

    [Fact]
    public async Task Create_NotCoach_ReturnsForbidden()
    {
        var result = await service.CreateAsync(juanaUser.Id, false,
            new CreateTrainingSlotRequest(sub14.Id, DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(19, 30), null), Ct);

        Assert.Equal((OperationErrorType.Forbidden, "NotMatchManager"), (result.ErrorType, result.ErrorCode));
        await trainings.DidNotReceiveWithAnyArgs().Create(default, default, default, default, default, default, default, Ct);
    }

    [Fact]
    public async Task Create_ByCoach_NotifiesThePlayersOrTheirHolders()
    {
        trainings.Create(default, default, default, default, default, default, default, Ct).ReturnsForAnyArgs(Slot(sub14));

        var slot = Success(await service.CreateAsync(coachId, false,
            new CreateTrainingSlotRequest(sub14.Id, DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(19, 30), "Cancha 2"), Ct));

        Assert.Equal(("Hockey", "Sub 14"), (slot.SportName, slot.CategoryName));
        var sent = Published();
        Assert.Equal(new[] { juanaUser.Id, martaUser.Id }.Order(), sent.Select(n => n.UserId).Order());
        Assert.All(sent, n => Assert.Equal(
            (NotificationType.TrainingScheduled, "Nuevo horario de entrenamiento: Sub 14", "Hockey · los martes de 18:00 a 19:30 en Cancha 2.", "/", false),
            (n.Type, n.Title, n.Body, n.Link, n.SendEmail)));
    }

    [Fact]
    public async Task Update_SameSchedule_DoesNotNotify_ChangedDoes()
    {
        var before = Slot(sub14);
        trainings.Get(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        trainings.Update(before.Id, default, default, default, default, Ct).ReturnsForAnyArgs(before, before with { StartTime = new TimeOnly(19, 0) });
        var request = new UpdateTrainingSlotRequest(DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(19, 30), "Cancha 2");

        Success(await service.UpdateAsync(coachId, false, before.Id, request, Ct));
        Assert.Empty(Published());

        Success(await service.UpdateAsync(coachId, false, before.Id, request with { StartTime = new TimeOnly(19, 0) }, Ct));
        Assert.All(Published(), n => Assert.Equal("Cambió el horario de entrenamiento: Sub 14", n.Title));
        Assert.Equal(2, Published().Count);
    }

    [Fact]
    public async Task Cancel_NotifiesWithTheReason()
    {
        var slot = Slot(sub14);
        trainings.Get(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        trainings.Cancel(slot.Id, Tuesday, "Lluvia", coachId, Arg.Any<CancellationToken>())
            .Returns(slot with { Cancellations = [new TrainingCancellationDto(Tuesday, "Lluvia")] });

        var cancelled = Success(await service.CancelAsync(coachId, false, slot.Id, new CancelTrainingRequest(Tuesday, "Lluvia"), Ct));

        Assert.Single(cancelled.Cancellations);
        Assert.All(Published(), n => Assert.Equal(
            (NotificationType.TrainingCancelled, "Se suspende el entrenamiento: Sub 14", "Hockey · martes 29/09 de 18:00 a 19:30. Motivo: Lluvia", true),
            (n.Type, n.Title, n.Body, n.SendEmail)));
    }

    [Fact]
    public async Task Restore_AndDelete_Notify()
    {
        var slot = Slot(sub14);
        trainings.Get(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        trainings.Restore(slot.Id, Tuesday, Arg.Any<CancellationToken>()).Returns(slot);
        trainings.Delete(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        Success(await service.RestoreAsync(coachId, false, slot.Id, Tuesday, Ct));
        Assert.True(Success(await service.DeleteAsync(coachId, false, slot.Id, Ct)));

        Assert.Equal(
            ["Se vuelve a entrenar: Sub 14", "Se quitó un horario de entrenamiento: Sub 14"],
            Published().Select(n => n.Title).Distinct());
    }

    [Fact]
    public async Task Admin_ManagesWithoutCoaching()
    {
        trainings.GetByCategories(default!, Ct).ReturnsForAnyArgs([Slot(sub14)]);

        Assert.Single(Success(await service.GetByCategoryAsync(Guid.NewGuid(), true, sub14.Id, Ct)));
    }

    [Fact]
    public async Task Committee_ManagesEveryCategoryOfItsSport_NotOthers()
    {
        var committeeId = Guid.NewGuid();
        members.GetCurrentCommitteeSportIds(committeeId, Arg.Any<CancellationToken>()).Returns([sub14.SportId]);
        trainings.GetByCategories(default!, Ct).ReturnsForAnyArgs([Slot(sub14)]);

        Assert.Single(Success(await service.GetByCategoryAsync(committeeId, false, sub14.Id, Ct)));
        var other = await service.GetByCategoryAsync(committeeId, false, sub10.Id, Ct);
        Assert.Equal((OperationErrorType.Forbidden, "NotMatchManager"), (other.ErrorType, other.ErrorCode));
    }

    [Fact]
    public async Task GetMyUpcoming_ByCommittee_CanManageTheSportsCategories()
    {
        var committeeId = Guid.NewGuid();
        members.GetCurrentCommitteeSportIds(committeeId, Arg.Any<CancellationToken>()).Returns([sub14.SportId]);
        catalog.GetAllSports(Arg.Any<CancellationToken>()).Returns([
            new SportCatalogDto(sub14.SportId, "Hockey", true, [new CategoryCatalogDto(sub14.Id, "Sub 14", CategoryGender.Female, 13, 14, true)])]);
        trainings.GetByCategories(default!, Ct).ReturnsForAnyArgs([Slot(sub14)]);

        var week = Success(await service.GetMyUpcomingAsync(committeeId, false, 7, Ct));

        Assert.True(Assert.Single(week).CanManage);
        await trainings.Received(1).GetByCategories(
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Single() == sub14.Id), Arg.Any<CancellationToken>());
    }
}
