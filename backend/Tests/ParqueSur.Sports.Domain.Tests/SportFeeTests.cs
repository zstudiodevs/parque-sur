using System.Globalization;
using ParqueSur.Sports.Domain.Entities;
using ParqueSur.Sports.Domain.Exceptions;

namespace ParqueSur.Sports.Domain.Tests;

public class SportFeeTests
{
    private static readonly DateOnly Today = new(2026, 9, 27);

    [Theory]
    [InlineData("0")]
    [InlineData("15000")]
    [InlineData("15000.50")]
    public void Create_ValidAmount_Succeeds(string value)
    {
        var amount = decimal.Parse(value, CultureInfo.InvariantCulture);

        var fee = Sport.Create("Hockey").AddFee(amount, Today);

        Assert.Equal(amount, fee.Amount);
        Assert.Equal(Today, fee.ValidFrom);
    }

    [Fact]
    public void Create_NegativeAmount_Throws() =>
        Assert.Throws<SportFeeAmountNegativeException>(() => Sport.Create("Hockey").AddFee(-0.01m, Today));

    [Fact]
    public void Create_MoreThanTwoDecimals_Throws() =>
        Assert.Throws<SportFeeAmountPrecisionException>(() => Sport.Create("Hockey").AddFee(100.005m, Today));
}
