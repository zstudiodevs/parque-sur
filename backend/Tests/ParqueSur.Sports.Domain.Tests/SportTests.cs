using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Domain.Constants;
using ParqueSur.Sports.Domain.Entities;
using ParqueSur.Sports.Domain.Exceptions;

namespace ParqueSur.Sports.Domain.Tests;

public class SportTests
{
    private static readonly DateOnly Today = new(2026, 9, 27);

    [Fact]
    public void Create_TrimsNameAndStartsActive()
    {
        var sport = Sport.Create("  Hockey  ");

        Assert.Equal("Hockey", sport.Name);
        Assert.True(sport.IsActive);
        Assert.Empty(sport.Categories);
        Assert.Empty(sport.Fees);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyName_Throws(string? name) =>
        Assert.Throws<SportNameNullOrEmptyException>(() => Sport.Create(name!));

    [Fact]
    public void Create_NameTooShort_Throws() =>
        Assert.Throws<SportNameMinLengthException>(() => Sport.Create(new string('a', SportConstants.NameMinLength - 1)));

    [Fact]
    public void Create_NameTooLong_Throws() =>
        Assert.Throws<SportNameMaxLengthException>(() => Sport.Create(new string('a', SportConstants.NameMaxLength + 1)));

    [Theory]
    [InlineData(SportConstants.NameMinLength)]
    [InlineData(SportConstants.NameMaxLength)]
    public void Create_NameAtLimits_Succeeds(int length) =>
        Assert.Equal(length, Sport.Create(new string('a', length)).Name.Length);

    [Fact]
    public void DeactivateAndActivate_ToggleIsActive()
    {
        var sport = Sport.Create("Básquet");

        sport.Deactivate();
        Assert.False(sport.IsActive);

        sport.Activate();
        Assert.True(sport.IsActive);
    }

    // --- Categorías ------------------------------------------------------------------------------

    [Fact]
    public void AddCategory_AddsToSport()
    {
        var sport = Sport.Create("Hockey");

        var category = sport.AddCategory("Sub 14", CategoryGender.Female, 13, 14);

        Assert.Same(category, sport.FindCategory(category.Id));
        Assert.Equal(sport.Id, category.SportId);
    }

    [Fact]
    public void AddCategory_SameNameAndGenderIgnoringCase_Throws()
    {
        var sport = Sport.Create("Hockey");
        sport.AddCategory("Sub 14", CategoryGender.Female, 13, 14);

        Assert.Throws<CategoryDuplicateException>(() => sport.AddCategory(" SUB 14 ", CategoryGender.Female, null, null));
    }

    [Fact]
    public void AddCategory_SameNameOtherGender_Succeeds()
    {
        var sport = Sport.Create("Hockey");
        sport.AddCategory("Sub 14", CategoryGender.Female, 13, 14);

        sport.AddCategory("Sub 14", CategoryGender.Male, 13, 14);

        Assert.Equal(2, sport.Categories.Count);
    }

    [Fact]
    public void UpdateCategory_KeepingItsOwnName_Succeeds()
    {
        var sport = Sport.Create("Hockey");
        var category = sport.AddCategory("Sub 14", CategoryGender.Female, 13, 14);

        sport.UpdateCategory(category, "sub 14", CategoryGender.Female, 12, 14);

        Assert.Equal("sub 14", category.Name);
        Assert.Equal(12, category.MinAge);
    }

    [Fact]
    public void UpdateCategory_ToAnotherCategoryName_Throws()
    {
        var sport = Sport.Create("Hockey");
        sport.AddCategory("Sub 14", CategoryGender.Female, 13, 14);
        var other = sport.AddCategory("Sub 16", CategoryGender.Female, 15, 16);

        Assert.Throws<CategoryDuplicateException>(() => sport.UpdateCategory(other, "Sub 14", CategoryGender.Female, 15, 16));
    }

    // --- Aranceles -------------------------------------------------------------------------------

    [Fact]
    public void AddFee_AfterLatest_Succeeds()
    {
        var sport = Sport.Create("Hockey");
        sport.AddFee(1000, Today);

        var fee = sport.AddFee(1500, Today.AddDays(1));

        Assert.Same(fee, sport.FindFee(fee.Id));
        Assert.Equal(2, sport.Fees.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddFee_NotAfterLatest_Throws(int daysFromLatest)
    {
        var sport = Sport.Create("Hockey");
        sport.AddFee(1000, Today);

        Assert.Throws<SportFeeValidFromException>(() => sport.AddFee(1500, Today.AddDays(daysFromLatest)));
    }

    [Fact]
    public void FeeAt_ReturnsLatestStartedOnOrBeforeDate()
    {
        var sport = Sport.Create("Hockey");
        var first = sport.AddFee(1000, Today.AddMonths(-2));
        var second = sport.AddFee(1500, Today);
        sport.AddFee(2000, Today.AddMonths(1));

        Assert.Null(sport.FeeAt(Today.AddMonths(-2).AddDays(-1)));
        Assert.Same(first, sport.FeeAt(Today.AddMonths(-2)));
        Assert.Same(first, sport.FeeAt(Today.AddDays(-1)));
        Assert.Same(second, sport.FeeAt(Today));
        Assert.Same(second, sport.FeeAt(Today.AddMonths(1).AddDays(-1)));
    }

    [Fact]
    public void RemoveFee_NotStarted_Removes()
    {
        var sport = Sport.Create("Hockey");
        var fee = sport.AddFee(1000, Today.AddDays(1));

        sport.RemoveFee(fee, Today);

        Assert.Empty(sport.Fees);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RemoveFee_AlreadyStarted_Throws(int daysFromToday)
    {
        var sport = Sport.Create("Hockey");
        var fee = sport.AddFee(1000, Today.AddDays(daysFromToday));

        Assert.Throws<SportFeeNotRemovableException>(() => sport.RemoveFee(fee, Today));
        Assert.Single(sport.Fees);
    }

    [Fact]
    public void Names_WithMarkupOrLinks_Throw()
    {
        var sport = Sport.Create("Hockey");

        Assert.Throws<MarkupNotAllowedException>(() => sport.SetName("<b>Hockey</b>"));
        Assert.Throws<LinkNotAllowedException>(() => sport.SetName("Hockey sitio.com"));
        Assert.Throws<MarkupNotAllowedException>(() => sport.AddCategory("<i>Sub 14", CategoryGender.Female, null, 14));
    }
}
