using ParqueSur.Sports.Contracts;

namespace ParqueSur.Sports.Domain.Tests;

public class SportAgeTests
{
    [Theory]
    [InlineData(2012, 1, 1, 2026, 14)]
    [InlineData(2012, 12, 31, 2026, 14)]
    [InlineData(2012, 12, 31, 2027, 15)]
    public void For_IsAgeOnDecember31(int year, int month, int day, int onYear, int expected) =>
        Assert.Equal(expected, SportAge.For(new DateOnly(year, month, day), onYear));
}
