using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Entities;
using ParqueSur.Schedule.Domain.Exceptions;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Domain.Tests;

public class MatchTests
{
    private static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StartsAt = Now.AddDays(7);
    private static readonly Guid CoachId = Guid.NewGuid();
    private static readonly Guid Juana = Guid.NewGuid();
    private static readonly Guid Lucia = Guid.NewGuid();

    private static Match Create(
        DateTime? startsAt = null,
        DateTime? meetAt = null,
        string opponent = "Club Atlético",
        bool isHome = true,
        string? location = null,
        string? notes = null,
        params Guid[] called) =>
        Match.Create(
            Guid.NewGuid(), Guid.NewGuid(), startsAt ?? StartsAt, meetAt, opponent, isHome, location, notes,
            called.Length == 0 ? [Juana, Lucia] : called, CoachId, Now);

    // --- Alta --------------------------------------------------------------------------------------

    [Fact]
    public void Create_SetsDataAndPendingCallups()
    {
        var match = Create(meetAt: StartsAt.AddHours(-1), opponent: " Club Atlético ", isHome: false, location: " Cancha 2 ", notes: " Traer camiseta alternativa ");

        Assert.Equal(
            (StartsAt, (DateTime?)StartsAt.AddHours(-1), "Club Atlético", false, "Cancha 2", "Traer camiseta alternativa", MatchStatus.Scheduled, CoachId),
            (match.StartsAt, match.MeetAt, match.Opponent, match.IsHome, match.Location, match.Notes, match.Status, match.CreatedByUserId));
        Assert.Equal([Juana, Lucia], match.Callups.Select(c => c.MemberId));
        Assert.All(match.Callups, c => Assert.Equal((CallupResponse.Pending, match.Id), (c.Response, c.MatchId)));
    }

    [Fact]
    public void Create_RepeatedMember_IsCalledOnce() =>
        Assert.Single(Create(called: [Juana, Juana]).Callups);

    [Fact]
    public void Create_BlankOptionalTexts_AreNull()
    {
        var match = Create(location: "  ", notes: "");

        Assert.Equal(((string?)null, (string?)null), (match.Location, match.Notes));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Create_NotInTheFuture_Throws(int minutes) =>
        Assert.Throws<MatchStartsInPastException>(() => Create(startsAt: Now.AddMinutes(minutes)));

    [Fact]
    public void Create_MeetAfterStart_Throws() =>
        Assert.Throws<MatchMeetAfterStartException>(() => Create(meetAt: StartsAt.AddMinutes(1)));

    [Fact]
    public void Create_MeetAtStart_IsValid() =>
        Assert.Equal(StartsAt, Create(meetAt: StartsAt).MeetAt);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyOpponent_Throws(string opponent) =>
        Assert.Throws<MatchOpponentNullOrEmptyException>(() => Create(opponent: opponent));

    [Fact]
    public void Create_OpponentLengths()
    {
        Assert.Throws<MatchOpponentMinLengthException>(() => Create(opponent: new string('a', MatchConstants.OpponentMinLength - 1)));
        Assert.Equal(MatchConstants.OpponentMinLength, Create(opponent: new string('a', MatchConstants.OpponentMinLength)).Opponent.Length);
        Assert.Equal(MatchConstants.OpponentMaxLength, Create(opponent: new string('a', MatchConstants.OpponentMaxLength)).Opponent.Length);
        Assert.Throws<MatchOpponentMaxLengthException>(() => Create(opponent: new string('a', MatchConstants.OpponentMaxLength + 1)));
    }

    [Fact]
    public void Create_LocationAndNotesTooLong_Throw()
    {
        Assert.Equal(MatchConstants.LocationMaxLength, Create(location: new string('a', MatchConstants.LocationMaxLength)).Location!.Length);
        Assert.Throws<MatchLocationMaxLengthException>(() => Create(location: new string('a', MatchConstants.LocationMaxLength + 1)));
        Assert.Equal(MatchConstants.NotesMaxLength, Create(notes: new string('a', MatchConstants.NotesMaxLength)).Notes!.Length);
        Assert.Throws<MatchNotesMaxLengthException>(() => Create(notes: new string('a', MatchConstants.NotesMaxLength + 1)));
    }

    // --- Edición -----------------------------------------------------------------------------------

    [Fact]
    public void Update_ChangesDetails()
    {
        var match = Create();

        match.Update(StartsAt.AddDays(1), null, "Otro club", false, "Su cancha", null, Now);

        Assert.Equal((StartsAt.AddDays(1), "Otro club", false, "Su cancha"), (match.StartsAt, match.Opponent, match.IsHome, match.Location));
    }

    [Fact]
    public void Update_AfterStart_Throws()
    {
        var match = Create();

        Assert.Throws<MatchAlreadyStartedException>(() =>
            match.Update(StartsAt.AddDays(1), null, "Otro club", true, null, null, StartsAt));
    }

    [Fact]
    public void Update_Cancelled_Throws()
    {
        var match = Create();
        match.Cancel(Now);

        Assert.Throws<MatchCancelledException>(() => match.Update(StartsAt, null, "Otro club", true, null, null, Now));
    }

    // --- Citación ----------------------------------------------------------------------------------

    [Fact]
    public void SetCallups_KeepsResponsesOfThoseStillCalled()
    {
        var match = Create();
        match.Respond(Juana, CallupResponse.Confirmed, null, Juana, Now);
        var tomas = Guid.NewGuid();

        match.SetCallups([Juana, tomas], Now);

        Assert.Equal(
            [(Juana, CallupResponse.Confirmed), (tomas, CallupResponse.Pending)],
            match.Callups.Select(c => (c.MemberId, c.Response)));
    }

    [Fact]
    public void SetCallups_AfterStart_Throws()
    {
        var match = Create();

        Assert.Throws<MatchAlreadyStartedException>(() => match.SetCallups([Juana], StartsAt.AddMinutes(1)));
    }

    // --- Suspensión --------------------------------------------------------------------------------

    [Fact]
    public void Cancel_SetsStatusAndInstant()
    {
        var match = Create();

        match.Cancel(Now);

        Assert.Equal((MatchStatus.Cancelled, (DateTime?)Now), (match.Status, match.CancelledAt));
        Assert.False(match.IsOpenAt(Now));
    }

    [Fact]
    public void Cancel_Twice_Throws()
    {
        var match = Create();
        match.Cancel(Now);

        Assert.Throws<MatchCancelledException>(() => match.Cancel(Now));
    }

    // --- Respuestas --------------------------------------------------------------------------------

    [Fact]
    public void Respond_RecordsResponseWhoAndWhen()
    {
        var match = Create();
        var holder = Guid.NewGuid();

        match.Respond(Lucia, CallupResponse.Declined, " Está enferma ", holder, Now);

        var callup = match.Callups.Single(c => c.MemberId == Lucia);
        Assert.Equal(
            (CallupResponse.Declined, (DateTime?)Now, (Guid?)holder, "Está enferma"),
            (callup.Response, callup.RespondedAt, callup.RespondedByUserId, callup.Note));
    }

    [Fact]
    public void Respond_CanChangeItsMind()
    {
        var match = Create();
        match.Respond(Juana, CallupResponse.Declined, "No puedo", Juana, Now);

        match.Respond(Juana, CallupResponse.Confirmed, null, Juana, Now.AddHours(1));

        var callup = match.Callups.Single(c => c.MemberId == Juana);
        Assert.Equal((CallupResponse.Confirmed, (string?)null), (callup.Response, callup.Note));
    }

    [Fact]
    public void Respond_NotCalled_Throws() =>
        Assert.Throws<MemberNotCalledException>(() => Create().Respond(Guid.NewGuid(), CallupResponse.Confirmed, null, Juana, Now));

    [Fact]
    public void Respond_Pending_Throws() =>
        Assert.Throws<CallupResponseInvalidException>(() => Create().Respond(Juana, CallupResponse.Pending, null, Juana, Now));

    [Fact]
    public void Respond_NoteTooLong_Throws() =>
        Assert.Throws<CallupNoteMaxLengthException>(() =>
            Create().Respond(Juana, CallupResponse.Declined, new string('a', MatchConstants.CallupNoteMaxLength + 1), Juana, Now));

    [Fact]
    public void Respond_AfterStart_Throws() =>
        Assert.Throws<MatchAlreadyStartedException>(() => Create().Respond(Juana, CallupResponse.Confirmed, null, Juana, StartsAt));

    [Fact]
    public void Respond_Cancelled_Throws()
    {
        var match = Create();
        match.Cancel(Now);

        Assert.Throws<MatchCancelledException>(() => match.Respond(Juana, CallupResponse.Confirmed, null, Juana, Now));
    }

    [Fact]
    public void Limits_ClubRules()
    {
        // Literales: un cambio accidental de la constante rompe este test
        Assert.Equal((2, 100, 200, 1000, 200),
            (MatchConstants.OpponentMinLength, MatchConstants.OpponentMaxLength, MatchConstants.LocationMaxLength,
                MatchConstants.NotesMaxLength, MatchConstants.CallupNoteMaxLength));
    }

    [Fact]
    public void Create_WithMarkupOrLinks_Throws()
    {
        Assert.Throws<MarkupNotAllowedException>(() => Create(opponent: "<b>Club</b>"));
        Assert.Throws<LinkNotAllowedException>(() => Create(opponent: "Club sitio.com"));
        Assert.Throws<MarkupNotAllowedException>(() => Create(location: "<a href=x>"));
        Assert.Throws<MarkupNotAllowedException>(() => Create(notes: "<script>"));
    }

    [Fact]
    public void Create_LocationAdmitsTheLinkToTheMap() =>
        Assert.Equal("Cancha 2 https://maps.test/x", Create(location: "Cancha 2 https://maps.test/x").Location);
}
