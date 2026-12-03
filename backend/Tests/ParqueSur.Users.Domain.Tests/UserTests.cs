using ParqueSur.Shared.Enums;
using ParqueSur.Users.Domain.Constants;
using ParqueSur.Users.Domain.Entities;
using ParqueSur.Users.Domain.Enums;
using ParqueSur.Users.Domain.Exceptions;

namespace ParqueSur.Users.Domain.Tests;

public class UserTests
{
    private static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 9, 27);

    private static User Create() =>
        User.Create("Juana", "Pérez", "Av. Siempre Viva 742", "Rosario", new DateOnly(1990, 5, 20), Gender.Female, "juana@parquesur.test", "+5491123456789", Today);

    private static string Text(int length) => new('a', length);

    [Fact]
    public void Create_SetsAllData()
    {
        var user = Create();

        Assert.Equal("Juana", user.FirstName);
        Assert.Equal("Pérez", user.LastName);
        Assert.Equal("Av. Siempre Viva 742", user.Address);
        Assert.Equal("Rosario", user.City);
        Assert.Equal(new DateOnly(1990, 5, 20), user.BirthDate);
        Assert.Equal(Gender.Female, user.Gender);
        Assert.Equal("+5491123456789", user.PhoneNumber);
        Assert.Equal(UserStatus.None, user.Status);
        Assert.Null(user.DeletedAt);
        Assert.Null(user.LastLoginAt);
    }

    [Fact]
    public void SetEmail_AlsoSetsUserNameAndNormalizedEmail()
    {
        var user = Create();

        user.SetEmail("Otra.Persona@ParqueSur.test");

        Assert.Equal("Otra.Persona@ParqueSur.test", user.Email);
        Assert.Equal("Otra.Persona@ParqueSur.test", user.UserName);
        Assert.Equal("OTRA.PERSONA@PARQUESUR.TEST", user.NormalizedEmail);
    }

    // --- Validaciones de texto -------------------------------------------------------------------

    private static readonly Dictionary<string, Action<User, string>> Setters = new()
    {
        ["FirstName"] = (u, v) => u.SetFirstName(v),
        ["LastName"] = (u, v) => u.SetLastName(v),
        ["Address"] = (u, v) => u.SetAddress(v),
        ["City"] = (u, v) => u.SetCity(v),
        ["Email"] = (u, v) => u.SetEmail(v),
        ["PhoneNumber"] = (u, v) => u.SetPhoneNumber(v),
    };

    public static TheoryData<string, string?, Type> InvalidValues => new()
    {
        { "FirstName", null, typeof(FirstNameNullOrEmptyException) },
        { "FirstName", "", typeof(FirstNameNullOrEmptyException) },
        { "FirstName", Text(UserConstants.FirstNameMinLength - 1), typeof(FirstNameMinLengthException) },
        { "FirstName", Text(UserConstants.FirstNameMaxLength + 1), typeof(FirstNameMaxLengthException) },
        { "LastName", null, typeof(LastNameNullOrEmptyException) },
        { "LastName", "", typeof(LastNameNullOrEmptyException) },
        { "LastName", Text(UserConstants.LastNameMinLength - 1), typeof(LastNameMinLengthException) },
        { "LastName", Text(UserConstants.LastNameMaxLength + 1), typeof(LastNameMaxLengthException) },
        { "Address", null, typeof(AddressNullOrEmptyException) },
        { "Address", "", typeof(AddressNullOrEmptyException) },
        { "Address", Text(UserConstants.AddressMinLength - 1), typeof(AddressMinLengthException) },
        { "Address", Text(UserConstants.AddressMaxLength + 1), typeof(AddressMaxLengthException) },
        { "City", null, typeof(CityNullOrEmptyException) },
        { "City", "", typeof(CityNullOrEmptyException) },
        { "City", Text(UserConstants.CityMinLength - 1), typeof(CityMinLengthException) },
        { "City", Text(UserConstants.CityMaxLength + 1), typeof(CityMaxLengthException) },
        { "Email", null, typeof(EmailNullOrEmptyException) },
        { "Email", "", typeof(EmailNullOrEmptyException) },
        { "Email", Text(UserConstants.EmailMaxLength - 10) + "@parque.com", typeof(EmailMaxLengthException) },
        { "Email", "sin-arroba", typeof(EmailInvalidFormatException) },
        { "Email", "Juana <juana@parquesur.test>", typeof(EmailInvalidFormatException) },
        { "Email", " juana@parquesur.test", typeof(EmailInvalidFormatException) },
        { "PhoneNumber", null, typeof(PhoneNumberNullOrEmptyException) },
        { "PhoneNumber", "", typeof(PhoneNumberNullOrEmptyException) },
        { "PhoneNumber", new string('1', UserConstants.PhoneNumberMinLength - 1), typeof(PhoneNumberMinLengthException) },
        { "PhoneNumber", new string('1', UserConstants.PhoneNumberMaxLength + 1), typeof(PhoneNumberMaxLengthException) },
        { "PhoneNumber", "11 2345-6789", typeof(PhoneNumberInvalidFormatException) },
        { "PhoneNumber", "54+91123456789", typeof(PhoneNumberInvalidFormatException) },
    };

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Setter_InvalidValue_ThrowsAndKeepsPreviousValue(string field, string? value, Type exceptionType)
    {
        var user = Create();
        var property = typeof(User).GetProperty(field)!;
        var previous = property.GetValue(user);

        var exception = Assert.ThrowsAny<Exception>(() => Setters[field](user, value!));

        Assert.IsType(exceptionType, exception);
        Assert.Equal(previous, property.GetValue(user));
    }

    public static TheoryData<string, string> ValidValues => new()
    {
        { "FirstName", Text(UserConstants.FirstNameMinLength) },
        { "FirstName", Text(UserConstants.FirstNameMaxLength) },
        { "LastName", Text(UserConstants.LastNameMinLength) },
        { "LastName", Text(UserConstants.LastNameMaxLength) },
        { "Address", Text(UserConstants.AddressMinLength) },
        { "Address", Text(UserConstants.AddressMaxLength) },
        { "City", Text(UserConstants.CityMinLength) },
        { "City", Text(UserConstants.CityMaxLength) },
        { "Email", Text(UserConstants.EmailMaxLength - 10) + "@parque.co" },
        { "PhoneNumber", new string('1', UserConstants.PhoneNumberMinLength) },
        { "PhoneNumber", "+" + new string('1', UserConstants.PhoneNumberMaxLength - 1) },
    };

    [Theory]
    [MemberData(nameof(ValidValues))]
    public void Setter_ValidValue_Sets(string field, string value)
    {
        var user = Create();

        Setters[field](user, value);

        Assert.Equal(value, typeof(User).GetProperty(field)!.GetValue(user));
    }

    // --- Nacimiento y género ---------------------------------------------------------------------

    [Fact]
    public void SetBirthDate_Today_Succeeds()
    {
        var user = Create();

        user.SetBirthDate(Today, Today);

        Assert.Equal(Today, user.BirthDate);
    }

    [Fact]
    public void SetBirthDate_InFuture_Throws() =>
        Assert.Throws<BirthDateInFutureException>(() => Create().SetBirthDate(Today.AddDays(1), Today));

    [Fact]
    public void SetGender_Invalid_Throws() =>
        Assert.Throws<GenderInvalidException>(() => Create().SetGender((Gender)99));

    // --- Estado ----------------------------------------------------------------------------------

    [Fact]
    public void ActivateAndDeactivate_ChangeStatus()
    {
        var user = Create();

        user.Activate();
        Assert.Equal(UserStatus.Active, user.Status);

        user.Deactivate();
        Assert.Equal(UserStatus.Inactive, user.Status);
    }

    [Fact]
    public void Delete_MarksDeleted()
    {
        var user = Create();

        user.Delete(Now);

        Assert.Equal(UserStatus.Deleted, user.Status);
        Assert.Equal(Now, user.DeletedAt);
    }

    [Fact]
    public void Deleted_CannotChangeStatus()
    {
        var user = Create();
        user.Delete(Now);

        Assert.Throws<UserDeletedException>(user.Activate);
        Assert.Throws<UserDeletedException>(user.Deactivate);
        Assert.Throws<UserDeletedException>(() => user.Delete(Now));
        Assert.Equal(UserStatus.Deleted, user.Status);
    }

    [Fact]
    public void RegisterLogin_SetsLastLoginAt()
    {
        var user = Create();

        user.RegisterLogin(Now);

        Assert.Equal(Now, user.LastLoginAt);
    }

    [Fact]
    public void SetWhatsAppConsent_StartsWithoutConsent_AndRecordsWhenAccepted()
    {
        var user = Create();
        Assert.Null(user.WhatsAppConsentAt);

        user.SetWhatsAppConsent(true, Now);

        Assert.Equal(Now, user.WhatsAppConsentAt);
    }

    [Fact]
    public void SetWhatsAppConsent_AcceptedAgain_KeepsTheFirstDate()
    {
        var user = Create();
        user.SetWhatsAppConsent(true, Now);

        user.SetWhatsAppConsent(true, Now.AddDays(3));

        Assert.Equal(Now, user.WhatsAppConsentAt);
    }

    [Fact]
    public void SetWhatsAppConsent_Withdrawn_ClearsTheDate()
    {
        var user = Create();
        user.SetWhatsAppConsent(true, Now);

        user.SetWhatsAppConsent(false, Now.AddDays(1));

        Assert.Null(user.WhatsAppConsentAt);
    }

    [Fact]
    public void AcceptPrivacyPolicy_StartsWithoutAcceptance_AndRecordsTheDate()
    {
        var user = Create();
        Assert.Null(user.PrivacyPolicyAcceptedAt);

        user.AcceptPrivacyPolicy(Now);

        Assert.Equal(Now, user.PrivacyPolicyAcceptedAt);
    }

    [Fact]
    public void AcceptPrivacyPolicy_AcceptedAgain_KeepsTheFirstDate()
    {
        var user = Create();
        user.AcceptPrivacyPolicy(Now);

        user.AcceptPrivacyPolicy(Now.AddDays(3));

        Assert.Equal(Now, user.PrivacyPolicyAcceptedAt);
    }
}
