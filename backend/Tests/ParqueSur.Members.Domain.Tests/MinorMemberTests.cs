using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

/// <summary>Datos propios de los menores sin cuenta (validados al agregarlos a la afiliación).</summary>
public class MinorMemberTests
{
    private static Member AddMinor(
        string firstName = "Juana", string lastName = "Pérez", DateOnly? birthDate = null, Gender gender = Gender.Female) =>
        Pending().AddMinor(firstName, lastName, birthDate ?? BornYearsAgo(8), gender, PlanKind.Family, addedByAdmin: false, Today, Now);

    [Fact]
    public void AddMinor_TrimsNames()
    {
        var minor = AddMinor(firstName: "  Juana ", lastName: " Pérez  ");

        Assert.Equal("Juana", minor.FirstName);
        Assert.Equal("Pérez", minor.LastName);
        Assert.Equal(MemberStatus.Pending, minor.Status);
    }

    [Fact]
    public void AddMinor_OneDayBeforeFifteen_Succeeds()
    {
        var minor = AddMinor(birthDate: BornYearsAgo(15).AddDays(1));

        Assert.NotNull(minor);
    }

    [Fact]
    public void AddMinor_TurningFifteenToday_Throws() =>
        Assert.Throws<DependentMaxAgeException>(() => AddMinor(birthDate: BornYearsAgo(15)));

    [Fact]
    public void AddMinor_BornToday_Succeeds() =>
        Assert.Equal(Today, AddMinor(birthDate: Today).BirthDate);

    [Fact]
    public void AddMinor_BirthDateInFuture_Throws() =>
        Assert.Throws<MinorBirthDateInFutureException>(() => AddMinor(birthDate: Today.AddDays(1)));

    [Fact]
    public void AddMinor_InvalidGender_Throws() =>
        Assert.Throws<MinorGenderInvalidException>(() => AddMinor(gender: (Gender)99));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AddMinor_EmptyFirstName_Throws(string? name) =>
        Assert.Throws<MinorFirstNameNullOrEmptyException>(() => AddMinor(firstName: name!));

    [Fact]
    public void AddMinor_FirstNameTooShort_Throws() =>
        Assert.Throws<MinorFirstNameMinLengthException>(() => AddMinor(firstName: new string('a', MemberConstants.FirstNameMinLength - 1)));

    [Fact]
    public void AddMinor_FirstNameTooLong_Throws() =>
        Assert.Throws<MinorFirstNameMaxLengthException>(() => AddMinor(firstName: new string('a', MemberConstants.FirstNameMaxLength + 1)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AddMinor_EmptyLastName_Throws(string? name) =>
        Assert.Throws<MinorLastNameNullOrEmptyException>(() => AddMinor(lastName: name!));

    [Fact]
    public void AddMinor_LastNameTooShort_Throws() =>
        Assert.Throws<MinorLastNameMinLengthException>(() => AddMinor(lastName: new string('a', MemberConstants.LastNameMinLength - 1)));

    [Fact]
    public void AddMinor_LastNameTooLong_Throws() =>
        Assert.Throws<MinorLastNameMaxLengthException>(() => AddMinor(lastName: new string('a', MemberConstants.LastNameMaxLength + 1)));

    [Theory]
    [InlineData(MemberConstants.FirstNameMinLength)]
    [InlineData(MemberConstants.FirstNameMaxLength)]
    public void AddMinor_NamesAtLimits_Succeed(int length)
    {
        // Ya normalizado ("Aaa"): se guarda igual
        var name = "A" + new string('a', length - 1);

        var minor = AddMinor(firstName: name, lastName: name);

        Assert.Equal(name, minor.FirstName);
        Assert.Equal(name, minor.LastName);
    }

    [Fact]
    public void AddMinor_NormalizesTheNames()
    {
        var minor = AddMinor(firstName: "  LUCÍA   belén ", lastName: "de la fuente");

        Assert.Equal(("Lucía Belén", "De la Fuente"), (minor.FirstName, minor.LastName));
    }

    [Fact]
    public void AddMinor_NameTooShortOnceNormalized_Throws() =>
        // Los espacios de más no cuentan para el largo
        Assert.Throws<MinorFirstNameMinLengthException>(() => AddMinor(firstName: "  ab  "));

    [Fact]
    public void AddMinor_WithMarkupOrLinks_Throws()
    {
        Assert.Throws<MinorFirstNameInvalidCharactersException>(() => AddMinor(firstName: "<b>Juana</b>"));
        Assert.Throws<MinorLastNameInvalidCharactersException>(() => AddMinor(lastName: "https://sitio.com"));
    }
}
