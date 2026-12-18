using Microsoft.AspNetCore.Identity;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Text;
using ParqueSur.Users.Domain.Constants;
using ParqueSur.Users.Domain.Enums;
using ParqueSur.Users.Domain.Exceptions;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ParqueSur.Users.Domain.Entities;

internal partial class User : IdentityUser<Guid>
{
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Street { get; private set; } = string.Empty;
    /// <summary>Número de la calle o "S/N". <c>null</c> solo en las cuentas anteriores a la dirección por partes (la dirección vieja quedó en <see cref="Street"/>).</summary>
    public string? StreetNumber { get; private set; }
    /// <summary>Piso y departamento (opcional).</summary>
    public string? Unit { get; private set; }
    public string City { get; private set; } = string.Empty;
    public DateOnly BirthDate { get; private set; } = DateOnly.MinValue;
    public Gender Gender { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; } = null;
    public DateTime? LastLoginAt { get; private set; } = null;
    /// <summary>Cuándo aceptó recibir avisos por WhatsApp (<c>null</c>: no aceptó o lo retiró). Lo exige la política de WhatsApp Business.</summary>
    public DateTime? WhatsAppConsentAt { get; private set; } = null;
    /// <summary>Cuándo aceptó la política de privacidad y los términos (al registrarse; <c>null</c> en las cuentas anteriores a la política).</summary>
    public DateTime? PrivacyPolicyAcceptedAt { get; private set; } = null;
    public UserStatus Status { get; private set; } = UserStatus.None;

    /// <summary>"Ciudad - Calle 123 - Dpto" (sin el último tramo si no hay departamento).</summary>
    public string FormattedAddress =>
        $"{City} - {Street}{(StreetNumber is null ? "" : $" {StreetNumber}")}{(Unit is null ? "" : $" - {Unit}")}";

    private User() { }
    public static User Create(string firstName, string lastName, string street, string streetNumber, string? unit, string city, DateOnly birthDate, Gender gender, string email, string phoneNumber, DateOnly today)
    {
        User user = new();
        user.SetFirstName(firstName);
        user.SetLastName(lastName);
        user.SetStreet(street);
        user.SetStreetNumber(streetNumber);
        user.SetUnit(unit);
        user.SetCity(city);
        user.SetBirthDate(birthDate, today);
        user.SetGender(gender);
        user.SetEmail(email);
        user.SetPhoneNumber(phoneNumber);
        return user;
    }

    /// <summary>Se guarda normalizado (<see cref="TextNormalizer.PersonName"/>); los largos se validan sobre el valor normalizado.</summary>
    public void SetFirstName(string firstName)
    {
        var value = TextNormalizer.PersonName(firstName);
        if (value.Length == 0)
            throw new FirstNameNullOrEmptyException(firstName);
        if (value.Length < UserConstants.FirstNameMinLength)
            throw new FirstNameMinLengthException(firstName);
        if (value.Length > UserConstants.FirstNameMaxLength)
            throw new FirstNameMaxLengthException(firstName);
        if (!TextRules.IsPersonName(value))
            throw new FirstNameInvalidCharactersException(firstName);

        FirstName = value;
    }

    public void SetLastName(string lastName)
    {
        var value = TextNormalizer.PersonName(lastName);
        if (value.Length == 0)
            throw new LastNameNullOrEmptyException(lastName);
        if (value.Length < UserConstants.LastNameMinLength)
            throw new LastNameMinLengthException(lastName);
        if (value.Length > UserConstants.LastNameMaxLength)
            throw new LastNameMaxLengthException(lastName);
        if (!TextRules.IsPersonName(value))
            throw new LastNameInvalidCharactersException(lastName);

        LastName = value;
    }

    public void SetStreet(string street)
    {
        var value = TextNormalizer.PlaceName(street);
        if (value.Length == 0)
            throw new StreetNullOrEmptyException(street);
        if (value.Length < UserConstants.StreetMinLength)
            throw new StreetMinLengthException(street);
        if (value.Length > UserConstants.StreetMaxLength)
            throw new StreetMaxLengthException(street);
        if (!TextRules.IsPlace(value))
            throw new StreetInvalidCharactersException(street);

        Street = value;
    }

    /// <summary>De 1 a 6 dígitos, o "S/N" si la casa no tiene número.</summary>
    public void SetStreetNumber(string streetNumber)
    {
        var value = TextNormalizer.StreetNumber(streetNumber);
        if (value.Length == 0)
            throw new StreetNumberNullOrEmptyException(streetNumber);
        if (!StreetNumberRegex().IsMatch(value))
            throw new StreetNumberInvalidException(streetNumber);

        StreetNumber = value;
    }

    /// <summary>Piso y departamento; vacío = sin departamento.</summary>
    public void SetUnit(string? unit)
    {
        var value = TextNormalizer.Unit(unit);
        if (value.Length > UserConstants.UnitMaxLength)
            throw new UnitMaxLengthException(unit ?? string.Empty);
        if (value.Length > 0 && !TextRules.IsPlace(value))
            throw new UnitInvalidCharactersException(unit ?? string.Empty);

        Unit = value.Length == 0 ? null : value;
    }

    public void SetCity(string city)
    {
        var value = TextNormalizer.PlaceName(city);
        if (value.Length == 0)
            throw new CityNullOrEmptyException(city);
        if (value.Length < UserConstants.CityMinLength)
            throw new CityMinLengthException(city);
        if (value.Length > UserConstants.CityMaxLength)
            throw new CityMaxLengthException(city);
        if (!TextRules.IsPlace(value))
            throw new CityInvalidCharactersException(city);

        City = value;
    }

    /// <param name="today">Hoy en el club: la fecha de nacimiento no puede ser posterior.</param>
    public void SetBirthDate(DateOnly birthDate, DateOnly today)
    {
        if (birthDate > today)
            throw new BirthDateInFutureException(birthDate);
        if (birthDate < UserConstants.MinBirthDate)
            throw new BirthDateTooOldException(birthDate);

        BirthDate = birthDate;
    }

    public void SetGender(Gender gender)
    {
        if (!Enum.IsDefined(gender))
            throw new GenderInvalidException(gender);

        Gender = gender;
    }

    public void SetEmail(string email)
    {
        if (string.IsNullOrEmpty(email))
            throw new EmailNullOrEmptyException(email);
        if (email.Length > UserConstants.EmailMaxLength)
            throw new EmailMaxLengthException(email);
        // MailAddress acepta dominios sin extensión ("juana@parquesur"), que en la práctica no existen: se exige
        // al menos un punto y una extensión de 2 letras o más ("juana@parquesur.com.ar")
        // Sin comillas ni signos: son válidos en un email ("<b>"@sitio.com), pero nadie los usa y solo sirven para inyectar
        if (email.IndexOfAny(UserConstants.EmailForbiddenCharacters) >= 0
            || !MailAddress.TryCreate(email, out var mailAddress) || mailAddress.Address != email
            || !EmailDomainRegex().IsMatch(mailAddress.Host))
            throw new EmailInvalidFormatException(email);

        Email = email;
        NormalizedEmail = email.ToUpperInvariant();
        UserName = email;
    }

    public void SetPhoneNumber(string phoneNumber)
    {
        if (string.IsNullOrEmpty(phoneNumber))
            throw new PhoneNumberNullOrEmptyException(phoneNumber);
        if (phoneNumber.Length < UserConstants.PhoneNumberMinLength)
            throw new PhoneNumberMinLengthException(phoneNumber);
        if (phoneNumber.Length > UserConstants.PhoneNumberMaxLength)
            throw new PhoneNumberMaxLengthException(phoneNumber);
        if (!PhoneNumberRegex().IsMatch(phoneNumber))
            throw new PhoneNumberInvalidFormatException(phoneNumber);

        PhoneNumber = phoneNumber;
    }

    public void Activate()
    {
        EnsureNotDeleted();

        Status = UserStatus.Active;
    }

    public void Deactivate()
    {
        EnsureNotDeleted();

        Status = UserStatus.Inactive;
    }

    public void Delete(DateTime now)
    {
        EnsureNotDeleted();

        Status = UserStatus.Deleted;
        DeletedAt = now;
    }

    public void RegisterLogin(DateTime now)
    {
        LastLoginAt = now;
    }

    /// <summary>Acepta (conserva la fecha si ya había aceptado) o retira el consentimiento para los avisos por WhatsApp.</summary>
    public void SetWhatsAppConsent(bool consent, DateTime now)
    {
        WhatsAppConsentAt = consent ? WhatsAppConsentAt ?? now : null;
    }

    /// <summary>Registra la aceptación de la política de privacidad; si ya la había aceptado, conserva la primera fecha.</summary>
    public void AcceptPrivacyPolicy(DateTime now)
    {
        PrivacyPolicyAcceptedAt ??= now;
    }

    private void EnsureNotDeleted()
    {
        if (Status == UserStatus.Deleted)
            throw new UserDeletedException(Id);
    }

    [GeneratedRegex(@"^\+?[0-9]+$")]
    private static partial Regex PhoneNumberRegex();

    [GeneratedRegex(@"^([0-9]{1,6}|S/N)$")]
    private static partial Regex StreetNumberRegex();

    [GeneratedRegex(@"^([^.]+\.)+\p{L}{2,}$")]
    private static partial Regex EmailDomainRegex();
}
