using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Entities;
using ParqueSur.Schedule.Domain.Exceptions;

namespace ParqueSur.Schedule.Domain.Tests;

public class TrainingSlotTests
{
    private static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);
    /// <summary>Domingo 27/09/2026.</summary>
    private static readonly DateOnly Today = new(2026, 9, 27);
    /// <summary>El martes que viene.</summary>
    private static readonly DateOnly Tuesday = new(2026, 9, 29);
    private static readonly Guid CoachId = Guid.NewGuid();

    private static TrainingSlot Create(
        DayOfWeek day = DayOfWeek.Tuesday, string start = "18:00", string end = "19:30", string? location = "Cancha 2") =>
        TrainingSlot.Create(Guid.NewGuid(), Guid.NewGuid(), day, TimeOnly.Parse(start), TimeOnly.Parse(end), location, CoachId);

    [Fact]
    public void Create_SetsTheWeeklySchedule()
    {
        var slot = Create(location: " Cancha 2 ");

        Assert.Equal(
            (DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(19, 30), "Cancha 2", CoachId),
            (slot.DayOfWeek, slot.StartTime, slot.EndTime, slot.Location, slot.CreatedByUserId));
        Assert.Empty(slot.Cancellations);
    }

    [Fact]
    public void Create_InvalidDay_Throws() =>
        Assert.Throws<TrainingDayInvalidException>(() => Create(day: (DayOfWeek)9));

    [Theory]
    [InlineData("19:30", "18:00")]
    [InlineData("18:00", "18:00")]
    public void Create_EndNotAfterStart_Throws(string start, string end) =>
        Assert.Throws<TrainingEndBeforeStartException>(() => Create(start: start, end: end));

    [Fact]
    public void Create_Location_BlankIsNull_TooLongThrows()
    {
        Assert.Null(Create(location: "  ").Location);
        Assert.Equal(TrainingConstants.LocationMaxLength, Create(location: new string('a', TrainingConstants.LocationMaxLength)).Location!.Length);
        Assert.Throws<TrainingLocationMaxLengthException>(() => Create(location: new string('a', TrainingConstants.LocationMaxLength + 1)));
    }

    [Fact]
    public void Cancel_ADayOfTheSchedule()
    {
        var slot = Create();

        slot.Cancel(Tuesday, " Lluvia ", CoachId, Today, Now);

        var cancellation = Assert.Single(slot.Cancellations);
        Assert.Equal((Tuesday, "Lluvia", CoachId, Now, slot.Id),
            (cancellation.Date, cancellation.Reason, cancellation.CancelledByUserId, cancellation.CancelledAt, cancellation.SlotId));
        Assert.True(slot.IsCancelledOn(Tuesday));
    }

    [Fact]
    public void Cancel_AnotherDayOfTheWeek_Throws() =>
        Assert.Throws<TrainingDateNotOnSlotDayException>(() => Create().Cancel(Tuesday.AddDays(1), null, CoachId, Today, Now));

    [Fact]
    public void Cancel_InThePast_Throws() =>
        Assert.Throws<TrainingDateInPastException>(() => Create().Cancel(Tuesday.AddDays(-7), null, CoachId, Today, Now));

    [Fact]
    public void Cancel_Twice_Throws()
    {
        var slot = Create();
        slot.Cancel(Tuesday, null, CoachId, Today, Now);

        Assert.Throws<TrainingAlreadyCancelledException>(() => slot.Cancel(Tuesday, null, CoachId, Today, Now));
    }

    [Fact]
    public void Cancel_ReasonTooLong_Throws() =>
        Assert.Throws<TrainingCancelReasonMaxLengthException>(() =>
            Create().Cancel(Tuesday, new string('a', TrainingConstants.CancelReasonMaxLength + 1), CoachId, Today, Now));

    [Fact]
    public void Restore_RemovesTheCancellation()
    {
        var slot = Create();
        slot.Cancel(Tuesday, null, CoachId, Today, Now);

        slot.Restore(Tuesday, Today);

        Assert.False(slot.IsCancelledOn(Tuesday));
    }

    [Fact]
    public void Restore_NotCancelled_Throws() =>
        Assert.Throws<TrainingNotCancelledException>(() => Create().Restore(Tuesday, Today));

    [Fact]
    public void Restore_InThePast_Throws() =>
        Assert.Throws<TrainingDateInPastException>(() => Create().Restore(Tuesday.AddDays(-7), Today));

    [Fact]
    public void Update_ToAnotherDay_DropsCancellationsThatNoLongerApply()
    {
        var slot = Create();
        slot.Cancel(Tuesday, null, CoachId, Today, Now);

        slot.Update(DayOfWeek.Thursday, new TimeOnly(19, 0), new TimeOnly(20, 0), null);

        Assert.Equal((DayOfWeek.Thursday, new TimeOnly(19, 0), (string?)null), (slot.DayOfWeek, slot.StartTime, slot.Location));
        Assert.Empty(slot.Cancellations);
    }

    [Fact]
    public void Limits_ClubRules() =>
        Assert.Equal((200, 200), (TrainingConstants.LocationMaxLength, TrainingConstants.CancelReasonMaxLength));
}
