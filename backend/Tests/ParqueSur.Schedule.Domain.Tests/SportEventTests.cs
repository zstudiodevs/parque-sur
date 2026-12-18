using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Entities;
using ParqueSur.Schedule.Domain.Exceptions;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Domain.Tests;

public class SportEventTests
{
    private static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StartsAt = Now.AddDays(10);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid Sub14 = Guid.NewGuid();
    private static readonly Guid Primera = Guid.NewGuid();
    private static readonly Guid Juana = Guid.NewGuid();

    private static SportEvent Create(
        string title = "Torneo de verano",
        string? description = null,
        DateTime? startsAt = null,
        DateTime? endsAt = null,
        string? location = null,
        params Guid[] categories) =>
        SportEvent.Create(Guid.NewGuid(), categories, title, description, startsAt ?? StartsAt, endsAt, location, UserId, Now);

    // --- Alta --------------------------------------------------------------------------------------

    [Fact]
    public void Create_SetsDataWithoutResponses()
    {
        var sportEvent = Create(" Torneo de verano ", " Traer vianda ", StartsAt, StartsAt.AddHours(6), " Club Náutico ", Sub14, Primera);

        Assert.Equal(
            ("Torneo de verano", "Traer vianda", StartsAt, (DateTime?)StartsAt.AddHours(6), "Club Náutico", SportEventStatus.Scheduled, UserId),
            (sportEvent.Title, sportEvent.Description, sportEvent.StartsAt, sportEvent.EndsAt, sportEvent.Location, sportEvent.Status, sportEvent.CreatedByUserId));
        Assert.Equal([Sub14, Primera], sportEvent.Categories.Select(c => c.CategoryId));
        Assert.All(sportEvent.Categories, c => Assert.Equal(sportEvent.Id, c.EventId));
        Assert.Empty(sportEvent.Responses);
    }

    [Fact]
    public void Create_WithoutCategories_IsForTheWholeSport() =>
        Assert.Empty(Create().Categories);

    [Fact]
    public void Create_RepeatedCategory_IsAddedOnce() =>
        Assert.Single(Create(categories: [Sub14, Sub14]).Categories);

    [Fact]
    public void Create_BlankOptionalTexts_AreNull()
    {
        var sportEvent = Create(description: " ", location: "");

        Assert.Equal(((string?)null, (string?)null), (sportEvent.Description, sportEvent.Location));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Create_NotInTheFuture_Throws(int minutes) =>
        Assert.Throws<SportEventStartsInPastException>(() => Create(startsAt: Now.AddMinutes(minutes)));

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void Create_EndNotAfterStart_Throws(int minutes) =>
        Assert.Throws<SportEventEndsBeforeStartException>(() => Create(endsAt: StartsAt.AddMinutes(minutes)));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyTitle_Throws(string title) =>
        Assert.Throws<SportEventTitleNullOrEmptyException>(() => Create(title));

    [Fact]
    public void Create_TextLengths()
    {
        Assert.Throws<SportEventTitleMinLengthException>(() => Create(new string('a', SportEventConstants.TitleMinLength - 1)));
        Assert.Equal(SportEventConstants.TitleMinLength, Create(new string('a', SportEventConstants.TitleMinLength)).Title.Length);
        Assert.Equal(SportEventConstants.TitleMaxLength, Create(new string('a', SportEventConstants.TitleMaxLength)).Title.Length);
        Assert.Throws<SportEventTitleMaxLengthException>(() => Create(new string('a', SportEventConstants.TitleMaxLength + 1)));
        Assert.Equal(SportEventConstants.DescriptionMaxLength, Create(description: new string('a', SportEventConstants.DescriptionMaxLength)).Description!.Length);
        Assert.Throws<SportEventDescriptionMaxLengthException>(() => Create(description: new string('a', SportEventConstants.DescriptionMaxLength + 1)));
        Assert.Equal(SportEventConstants.LocationMaxLength, Create(location: new string('a', SportEventConstants.LocationMaxLength)).Location!.Length);
        Assert.Throws<SportEventLocationMaxLengthException>(() => Create(location: new string('a', SportEventConstants.LocationMaxLength + 1)));
    }

    // --- Edición -----------------------------------------------------------------------------------

    [Fact]
    public void Update_ChangesDataAndCategories_KeepingTheExistingOnes()
    {
        var sportEvent = Create(categories: [Sub14, Primera]);
        var sub14Row = sportEvent.Categories.First().Id;
        var third = Guid.NewGuid();

        sportEvent.Update([Sub14, third], "Encuentro", "Desc", StartsAt.AddDays(1), null, "Cancha 2", Now);

        Assert.Equal(("Encuentro", "Desc", StartsAt.AddDays(1), "Cancha 2"), (sportEvent.Title, sportEvent.Description, sportEvent.StartsAt, sportEvent.Location));
        Assert.Equal([Sub14, third], sportEvent.Categories.Select(c => c.CategoryId));
        Assert.Equal(sub14Row, sportEvent.Categories.First().Id);
    }

    [Fact]
    public void Update_ToTheWholeSport_RemovesTheCategories()
    {
        var sportEvent = Create(categories: [Sub14]);

        sportEvent.Update([], "Torneo", null, StartsAt, null, null, Now);

        Assert.Empty(sportEvent.Categories);
    }

    [Fact]
    public void Update_Started_Throws()
    {
        var sportEvent = Create();

        Assert.Throws<SportEventAlreadyStartedException>(() =>
            sportEvent.Update([], "Torneo", null, StartsAt.AddDays(1), null, null, StartsAt));
    }

    // --- Suspensión --------------------------------------------------------------------------------

    [Fact]
    public void Cancel_MarksItAndBlocksChanges()
    {
        var sportEvent = Create();

        sportEvent.Cancel(Now);

        Assert.Equal((SportEventStatus.Cancelled, (DateTime?)Now, false), (sportEvent.Status, sportEvent.CancelledAt, sportEvent.IsOpenAt(Now)));
        Assert.Throws<SportEventCancelledException>(() => sportEvent.Cancel(Now));
        Assert.Throws<SportEventCancelledException>(() => sportEvent.Respond(Juana, CallupResponse.Confirmed, UserId, Now));
    }

    // --- Respuestas --------------------------------------------------------------------------------

    [Fact]
    public void Respond_AddsTheResponse_AndCanChangeIt()
    {
        var sportEvent = Create();

        sportEvent.Respond(Juana, CallupResponse.Confirmed, UserId, Now);
        sportEvent.Respond(Juana, CallupResponse.Declined, UserId, Now.AddHours(1));

        var response = Assert.Single(sportEvent.Responses);
        Assert.Equal((Juana, CallupResponse.Declined, Now.AddHours(1), UserId, sportEvent.Id),
            (response.MemberId, response.Response, response.RespondedAt, response.RespondedByUserId, response.EventId));
    }

    [Fact]
    public void Respond_Pending_Throws() =>
        Assert.Throws<SportEventResponseInvalidException>(() => Create().Respond(Juana, CallupResponse.Pending, UserId, Now));

    [Fact]
    public void Respond_Started_Throws() =>
        Assert.Throws<SportEventAlreadyStartedException>(() => Create().Respond(Juana, CallupResponse.Confirmed, UserId, StartsAt));

    [Fact]
    public void Create_WithMarkupOrLinks_Throws()
    {
        Assert.Throws<MarkupNotAllowedException>(() => Create(title: "<b>Torneo</b>"));
        Assert.Throws<LinkNotAllowedException>(() => Create(title: "Torneo sitio.com"));
        Assert.Throws<MarkupNotAllowedException>(() => Create(description: "<p>Hola</p>"));
    }
}
