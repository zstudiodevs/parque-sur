using ParqueSur.Shared.Enums;
using ParqueSur.Sports.Domain.Constants;
using ParqueSur.Sports.Domain.Entities;
using ParqueSur.Sports.Domain.Exceptions;

namespace ParqueSur.Sports.Domain.Tests;

public class CategoryTests
{
    private static Category Add(string name = "Sub 14", CategoryGender gender = CategoryGender.Female, int? minAge = null, int? maxAge = null) =>
        Sport.Create("Hockey").AddCategory(name, gender, minAge, maxAge);

    [Fact]
    public void Create_TrimsNameAndStartsActive()
    {
        var category = Add(name: "  Primera  ");

        Assert.Equal("Primera", category.Name);
        Assert.True(category.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_EmptyName_Throws(string name) =>
        Assert.Throws<CategoryNameNullOrEmptyException>(() => Add(name: name));

    [Fact]
    public void Create_NameTooShort_Throws() =>
        Assert.Throws<CategoryNameMinLengthException>(() => Add(name: new string('a', CategoryConstants.NameMinLength - 1)));

    [Fact]
    public void Create_NameTooLong_Throws() =>
        Assert.Throws<CategoryNameMaxLengthException>(() => Add(name: new string('a', CategoryConstants.NameMaxLength + 1)));

    [Fact]
    public void Create_InvalidGender_Throws() =>
        Assert.Throws<CategoryGenderInvalidException>(() => Add(gender: (CategoryGender)99));

    [Theory]
    [InlineData(CategoryConstants.AgeMin - 1, null)]
    [InlineData(CategoryConstants.AgeMax + 1, null)]
    [InlineData(null, CategoryConstants.AgeMin - 1)]
    [InlineData(null, CategoryConstants.AgeMax + 1)]
    public void Create_AgeOutOfRange_Throws(int? minAge, int? maxAge) =>
        Assert.Throws<CategoryAgeOutOfRangeException>(() => Add(minAge: minAge, maxAge: maxAge));

    [Fact]
    public void Create_MinAgeGreaterThanMaxAge_Throws() =>
        Assert.Throws<CategoryAgeRangeException>(() => Add(minAge: 15, maxAge: 14));

    [Theory]
    [InlineData(null, null)]
    [InlineData(CategoryConstants.AgeMin, CategoryConstants.AgeMax)]
    [InlineData(14, 14)]
    [InlineData(18, null)]
    public void Create_ValidAgeRange_Succeeds(int? minAge, int? maxAge)
    {
        var category = Add(minAge: minAge, maxAge: maxAge);

        Assert.Equal(minAge, category.MinAge);
        Assert.Equal(maxAge, category.MaxAge);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(11)]
    public void Create_MixedWithoutYouthMaxAge_Throws(int? maxAge) =>
        Assert.Throws<MixedCategoryMaxAgeException>(() => Add(gender: CategoryGender.Mixed, maxAge: maxAge));

    [Fact]
    public void Create_MixedAtMaxAge_Succeeds() =>
        Assert.Equal(CategoryGender.Mixed, Add(gender: CategoryGender.Mixed, maxAge: 10).Gender);

    [Fact]
    public void SetAgeRule_Invalid_KeepsPreviousRule()
    {
        var category = Add(minAge: 13, maxAge: 14);

        Assert.Throws<CategoryAgeRangeException>(() => category.SetAgeRule(CategoryGender.Female, 16, 15));

        Assert.Equal(13, category.MinAge);
        Assert.Equal(14, category.MaxAge);
    }

    [Theory]
    [InlineData(12, false)]
    [InlineData(13, true)]
    [InlineData(14, true)]
    [InlineData(15, false)]
    public void AcceptsAge_ChecksBothLimits(int sportAge, bool expected) =>
        Assert.Equal(expected, Add(minAge: 13, maxAge: 14).AcceptsAge(sportAge));

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public void AcceptsAge_WithoutLimits_AcceptsAll(int sportAge) =>
        Assert.True(Add().AcceptsAge(sportAge));

    [Fact]
    public void DeactivateAndActivate_ToggleIsActive()
    {
        var category = Add();

        category.Deactivate();
        Assert.False(category.IsActive);

        category.Activate();
        Assert.True(category.IsActive);
    }
}
