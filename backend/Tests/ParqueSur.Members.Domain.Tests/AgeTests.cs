using System.Globalization;
using ParqueSur.Members.Contracts;

namespace ParqueSur.Members.Domain.Tests;

public class AgeTests
{
    [Theory]
    [InlineData("2000-09-28", "2026-09-27", 25)]
    [InlineData("2000-09-27", "2026-09-27", 26)]
    [InlineData("2000-01-01", "2026-12-31", 26)]
    [InlineData("2026-09-27", "2026-09-27", 0)]
    // Nacidos un 29 de febrero: en años no bisiestos cumplen el 28.
    [InlineData("2008-02-29", "2026-02-27", 17)]
    [InlineData("2008-02-29", "2026-02-28", 18)]
    [InlineData("2008-02-29", "2028-02-29", 20)]
    public void On_ReturnsCompletedYears(string birthDate, string date, int expected) =>
        Assert.Equal(expected, Age.On(DateOnly.Parse(birthDate, CultureInfo.InvariantCulture), DateOnly.Parse(date, CultureInfo.InvariantCulture)));
}
