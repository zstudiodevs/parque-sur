using Microsoft.EntityFrameworkCore;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Repositories;
using ParqueSur.Schedule.Domain.Exceptions;
using ParqueSur.Schedule.Persistence.Exceptions;

namespace ParqueSur.Schedule.Persistence.Tests;

public class TrainingsRepositoryTests(ScheduleDatabaseFixture fixture) : ScheduleTest(fixture)
{
    private readonly Guid categoryId = Guid.NewGuid();

    private Task<T> Trainings<T>(Func<ITrainingsRepository, Task<T>> action) => Fixture.Run(action);

    private Task<TrainingSlotDataDto> CreateSlot(DayOfWeek day = DayOfWeek.Tuesday, int startHour = 18, Guid? category = null) =>
        Trainings(r => r.Create(Guid.NewGuid(), category ?? categoryId, day, new TimeOnly(startHour, 0), new TimeOnly(startHour + 1, 30),
            "Cancha 2", CoachId, Ct));

    /// <summary>El próximo día de la semana <paramref name="day"/> desde hoy (hoy incluido).</summary>
    private DateOnly Next(DayOfWeek day)
    {
        var date = Fixture.Clock.Today;
        while (date.DayOfWeek != day)
            date = date.AddDays(1);
        return date;
    }

    [Fact]
    public async Task Create_AndGet_RoundTrip()
    {
        var created = await CreateSlot();

        var stored = await Trainings(r => r.Get(created.Id, Ct));

        Assert.Equal(created, stored with { Cancellations = created.Cancellations });
        Assert.Equal((DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(19, 30), "Cancha 2"),
            (stored.DayOfWeek, stored.StartTime, stored.EndTime, stored.Location));
    }

    [Fact]
    public async Task Get_Unknown_Throws() =>
        await Assert.ThrowsAsync<TrainingSlotNotFoundException>(() => Trainings(r => r.Get(Guid.NewGuid(), Ct)));

    [Fact]
    public async Task GetByCategories_OrderedMondayFirstThenByTime()
    {
        var sunday = await CreateSlot(DayOfWeek.Sunday, 10);
        var tuesdayLate = await CreateSlot(DayOfWeek.Tuesday, 19);
        var monday = await CreateSlot(DayOfWeek.Monday, 18);
        var tuesdayEarly = await CreateSlot(DayOfWeek.Tuesday, 17);
        await CreateSlot(category: Guid.NewGuid());

        var slots = await Trainings(r => r.GetByCategories([categoryId], Ct));

        Assert.Equal([monday.Id, tuesdayEarly.Id, tuesdayLate.Id, sunday.Id], slots.Select(s => s.Id));
        Assert.Empty(await Trainings(r => r.GetByCategories([], Ct)));
    }

    [Fact]
    public async Task Cancel_AndRestore_Persist()
    {
        var slot = await CreateSlot();
        var tuesday = Next(DayOfWeek.Tuesday);

        var cancelled = await Trainings(r => r.Cancel(slot.Id, tuesday, "Lluvia", CoachId, Ct));
        Assert.Equal([new TrainingCancellationDto(tuesday, "Lluvia")], cancelled.Cancellations);
        Assert.Equal([new TrainingCancellationDto(tuesday, "Lluvia")], (await Trainings(r => r.Get(slot.Id, Ct))).Cancellations);

        await Trainings(r => r.Restore(slot.Id, tuesday, Ct));
        Assert.Empty((await Trainings(r => r.Get(slot.Id, Ct))).Cancellations);
    }

    [Fact]
    public async Task Cancel_WrongDay_ThrowsAndSavesNothing()
    {
        var slot = await CreateSlot();

        await Assert.ThrowsAsync<TrainingDateNotOnSlotDayException>(() =>
            Trainings(r => r.Cancel(slot.Id, Next(DayOfWeek.Wednesday), null, CoachId, Ct)));

        Assert.Equal(0, await Db(db => db.TrainingCancellations.CountAsync(Ct)));
    }

    [Fact]
    public async Task PastCancellations_AreNotReturned()
    {
        var slot = await CreateSlot();
        var tuesday = Next(DayOfWeek.Tuesday);
        await Trainings(r => r.Cancel(slot.Id, tuesday, null, CoachId, Ct));

        // Una semana después, esa suspensión ya pasó
        Fixture.Clock.SetUtcNow(Fixture.Clock.UtcNow.AddDays(8));

        Assert.Empty((await Trainings(r => r.Get(slot.Id, Ct))).Cancellations);
    }

    [Fact]
    public async Task Update_ToAnotherDay_DropsItsCancellations()
    {
        var slot = await CreateSlot();
        await Trainings(r => r.Cancel(slot.Id, Next(DayOfWeek.Tuesday), null, CoachId, Ct));

        var updated = await Trainings(r => r.Update(slot.Id, DayOfWeek.Thursday, new TimeOnly(19, 0), new TimeOnly(20, 0), null, Ct));

        Assert.Equal((DayOfWeek.Thursday, (string?)null), (updated.DayOfWeek, updated.Location));
        Assert.Equal(0, await Db(db => db.TrainingCancellations.CountAsync(Ct)));
    }

    [Fact]
    public async Task Delete_RemovesTheSlotAndItsCancellations()
    {
        var slot = await CreateSlot();
        await Trainings(r => r.Cancel(slot.Id, Next(DayOfWeek.Tuesday), null, CoachId, Ct));

        var deleted = await Trainings(r => r.Delete(slot.Id, Ct));

        Assert.Equal(slot.Id, deleted.Id);
        Assert.Equal((0, 0), (await Db(db => db.TrainingSlots.CountAsync(Ct)), await Db(db => db.TrainingCancellations.CountAsync(Ct))));
    }
}
