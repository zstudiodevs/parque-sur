using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Domain.Exceptions;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

public class SportCommitteeAssignmentTests
{
    private static SportCommitteeAssignment Create(DateOnly from) =>
        SportCommitteeAssignment.Create(Guid.NewGuid(), Guid.NewGuid(), from);

    [Fact]
    public void Create_SetsDataWithoutEnd()
    {
        var memberId = Guid.NewGuid();
        var sportId = Guid.NewGuid();

        var assignment = SportCommitteeAssignment.Create(memberId, sportId, Today);

        Assert.Equal((memberId, sportId, Today), (assignment.MemberId, assignment.SportId, assignment.From));
        Assert.Null(assignment.To);
        Assert.NotEqual(Guid.Empty, assignment.Id);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(365, true)]
    public void IsCurrentOn_WithoutEnd_FromStartOnwards(int daysFromStart, bool expected) =>
        Assert.Equal(expected, Create(Today).IsCurrentOn(Today.AddDays(daysFromStart)));

    [Fact]
    public void End_SetsYesterdayAsLastDay()
    {
        var assignment = Create(Today.AddDays(-10));

        assignment.End(Today);

        Assert.Equal(Today.AddDays(-1), assignment.To);
        Assert.True(assignment.IsCurrentOn(Today.AddDays(-1)));
        Assert.False(assignment.IsCurrentOn(Today));
        Assert.True(assignment.HasEndedBy(Today));
    }

    [Fact]
    public void End_StartedYesterday_Succeeds()
    {
        var assignment = Create(Today.AddDays(-1));

        assignment.End(Today);

        Assert.Equal(assignment.From, assignment.To);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void End_NotStartedBeforeToday_Throws(int daysFromToday) =>
        Assert.Throws<CommitteeAssignmentNotEndableException>(() => Create(Today.AddDays(daysFromToday)).End(Today));

    [Fact]
    public void End_AlreadyEnded_Throws()
    {
        var assignment = Create(Today.AddDays(-10));
        assignment.End(Today.AddDays(-2));

        Assert.Throws<CommitteeAssignmentNotEndableException>(() => assignment.End(Today));
        Assert.Equal(Today.AddDays(-3), assignment.To);
    }
}
