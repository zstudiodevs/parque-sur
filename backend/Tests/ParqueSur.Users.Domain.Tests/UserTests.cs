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
        User.Create("Juana", "Pérez", "Av. Siempre Viva", "742", "4B", "Rosario", new DateOnly(1990, 5, 20), Gender.Female, "juana@parquesur.test", "+5491123456789", Today);

    private static string Text(int length) => new('a', length);

    /// <summary>Texto de ese largo que ya está normalizado ("Aaaa"): se guarda igual.</summary>
    private static string Name(int length) => "A" + new string('a', length - 1);

    [Fact]
    public void Create_SetsAllData()
    {
        var user = Create();

        Assert.Equal("Juana", user.FirstName);
        Assert.Equal("Pérez", user.LastName);
        Assert.Equal("Av. Siempre Viva", user.Street);
        Assert.Equal("742", user.StreetNumber);
        Assert.Equal("4B", user.Unit);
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
        ["Street"] = (u, v) => u.SetStreet(v),
        ["StreetNumber"] = (u, v) => u.SetStreetNumber(v),
        ["Unit"] = (u, v) => u.SetUnit(v),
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
        { "FirstName", "   ", typeof(FirstNameNullOrEmptyException) },
        // Los largos se miden después de normalizar: los espacios de más no cuentan
        { "FirstName", "  ab  ", typeof(FirstNameMinLengthException) },
        { "Street", null, typeof(StreetNullOrEmptyException) },
        { "Street", "", typeof(StreetNullOrEmptyException) },
        { "Street", Text(UserConstants.StreetMinLength - 1), typeof(StreetMinLengthException) },
        { "Street", Text(UserConstants.StreetMaxLength + 1), typeof(StreetMaxLengthException) },
        { "StreetNumber", null, typeof(StreetNumberNullOrEmptyException) },
        { "StreetNumber", " ", typeof(StreetNumberNullOrEmptyException) },
        { "StreetNumber", "1234567", typeof(StreetNumberInvalidException) },
        { "StreetNumber", "12A", typeof(StreetNumberInvalidException) },
        { "StreetNumber", "sin número", typeof(StreetNumberInvalidException) },
        { "Unit", Text(UserConstants.UnitMaxLength + 1), typeof(UnitMaxLengthException) },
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
        { "Email", "juana@parquesur", typeof(EmailInvalidFormatException) },
        { "Email", "juana@parquesur.", typeof(EmailInvalidFormatException) },
        { "Email", "juana@parquesur.c", typeof(EmailInvalidFormatException) },
        { "Email", "juana@parquesur.123", typeof(EmailInvalidFormatException) },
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
        { "FirstName", Name(UserConstants.FirstNameMinLength) },
        { "FirstName", Name(UserConstants.FirstNameMaxLength) },
        { "LastName", Name(UserConstants.LastNameMinLength) },
        { "LastName", Name(UserConstants.LastNameMaxLength) },
        { "Street", Name(UserConstants.StreetMinLength) },
        { "Street", Name(UserConstants.StreetMaxLength) },
        { "StreetNumber", "1" },
        { "StreetNumber", new string('9', UserConstants.StreetNumberMaxLength) },
        { "StreetNumber", "S/N" },
        { "Unit", new string('1', UserConstants.UnitMaxLength) },
        { "City", Name(UserConstants.CityMinLength) },
        { "City", Name(UserConstants.CityMaxLength) },
        { "Email", Text(UserConstants.EmailMaxLength - 10) + "@parque.co" },
        { "Email", "juana.perez@parquesur.com.ar" },
        { "Email", "juana@mail.parquesur.org" },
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
    public void SetBirthDate_From1900_Succeeds()
    {
        var user = Create();

        user.SetBirthDate(new DateOnly(1900, 1, 1), Today);

        Assert.Equal(new DateOnly(1900, 1, 1), user.BirthDate);
    }

    [Fact]
    public void SetBirthDate_Before1900_Throws() =>
        Assert.Throws<BirthDateTooOldException>(() => Create().SetBirthDate(new DateOnly(1899, 12, 31), Today));

    // --- Normalización ---------------------------------------------------------------------------

    [Fact]
    public void Create_NormalizesNamesAndAddress()
    {
        var user = User.Create(
            "  MARIA  del carmen ", "de la FUENTE", "9 DE JULIO", "0123", "4b", "san nicolás de los arroyos",
            new DateOnly(1990, 5, 20), Gender.Female, "maria@parquesur.test", "+5491123456789", Today);

        Assert.Equal("Maria del Carmen", user.FirstName);
        Assert.Equal("De la Fuente", user.LastName);
        Assert.Equal("9 de Julio", user.Street);
        Assert.Equal("123", user.StreetNumber);
        Assert.Equal("4B", user.Unit);
        Assert.Equal("San Nicolás de los Arroyos", user.City);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetUnit_Empty_ClearsIt(string? unit)
    {
        var user = Create();

        user.SetUnit(unit);

        Assert.Null(user.Unit);
    }

    [Fact]
    public void FormattedAddress_JoinsCityStreetNumberAndUnit() =>
        Assert.Equal("Rosario - Av. Siempre Viva 742 - 4B", Create().FormattedAddress);

    [Fact]
    public void FormattedAddress_WithoutUnit_OmitsTheLastPart()
    {
        var user = Create();

        user.SetUnit(null);

        Assert.Equal("Rosario - Av. Siempre Viva 742", user.FormattedAddress);
    }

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

    // --- Textos que podrían terminar en un email del club -------------------------------------------

    [Theory]
    [InlineData("<a href='https://sitio.com'>Juana</a>")]
    [InlineData("Gana en https://sitio.com")]
    [InlineData("Juana 123")]
    public void SetNames_WithMarkupOrLinks_Throws(string value)
    {
        var user = Create();

        Assert.Throws<FirstNameInvalidCharactersException>(() => user.SetFirstName(value));
        Assert.Throws<LastNameInvalidCharactersException>(() => user.SetLastName(value));
        Assert.Equal(("Juana", "Pérez"), (user.FirstName, user.LastName));
    }

    [Fact]
    public void SetFirstName_WithADomain_IsNoLongerALink()
    {
        var user = Create();

        user.SetFirstName("Gana sitio.com");

        Assert.Equal("Gana Sitio. Com", user.FirstName);
    }

    [Fact]
    public void SetAddress_WithMarkup_Throws()
    {
        var user = Create();

        Assert.Throws<StreetInvalidCharactersException>(() => user.SetStreet("<b>Mitre</b>"));
        Assert.Throws<CityInvalidCharactersException>(() => user.SetCity("<b>Rosario</b>"));
        Assert.Throws<UnitInvalidCharactersException>(() => user.SetUnit("<b>4"));
    }

    [Theory]
    [InlineData("\"<b>\"@parquesur.test")]
    [InlineData("\"juana\"@parquesur.test")]
    [InlineData("Juana <juana@parquesur.test>")]
    public void SetEmail_WithQuotesOrSigns_Throws(string email) =>
        Assert.Throws<EmailInvalidFormatException>(() => Create().SetEmail(email));
}
