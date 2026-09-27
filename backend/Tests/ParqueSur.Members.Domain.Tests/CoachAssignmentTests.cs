using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Domain.Exceptions;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

public class CoachAssignmentTests
{
    private static CoachAssignment Create(DateOnly from, CoachRole role = CoachRole.HeadCoach) =>
        CoachAssignment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), role, from);

    [Fact]
    public void Create_SetsDataWithoutEnd()
    {
        var assignment = Create(Today, CoachRole.Assistant);

        Assert.Equal(CoachRole.Assistant, assignment.Role);
        Assert.Equal(Today, assignment.From);
        Assert.Null(assignment.To);
    }

    [Fact]
    public void Create_InvalidRole_Throws() =>
        Assert.Throws<CoachRoleInvalidException>(() => Create(Today, (CoachRole)99));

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
        Assert.False(assignment.HasEndedBy(Today.AddDays(-1)));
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
        Assert.Throws<CoachAssignmentNotEndableException>(() => Create(Today.AddDays(daysFromToday)).End(Today));

    [Fact]
    public void End_AlreadyEnded_Throws()
    {
        var assignment = Create(Today.AddDays(-10));
        assignment.End(Today.AddDays(-2));

        Assert.Throws<CoachAssignmentNotEndableException>(() => assignment.End(Today));
        Assert.Equal(Today.AddDays(-3), assignment.To);
    }
}
