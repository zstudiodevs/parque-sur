using Microsoft.AspNetCore.Identity;
using ParqueSur.Shared.Enums;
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
    public string Address { get; private set; } = string.Empty;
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

    private User() { }
    public static User Create(string firstName, string lastName, string address, string city, DateOnly birthDate, Gender gender, string email, string phoneNumber, DateOnly today)
    {
        User user = new();
        user.SetFirstName(firstName);
        user.SetLastName(lastName);
        user.SetAddress(address);
        user.SetCity(city);
        user.SetBirthDate(birthDate, today);
        user.SetGender(gender);
        user.SetEmail(email);
        user.SetPhoneNumber(phoneNumber);
        return user;
    }

    public void SetFirstName(string firstName)
    {
        if (string.IsNullOrEmpty(firstName))
            throw new FirstNameNullOrEmptyException(firstName);
        if (firstName.Length < UserConstants.FirstNameMinLength)
            throw new FirstNameMinLengthException(firstName);
        if (firstName.Length > UserConstants.FirstNameMaxLength)
            throw new FirstNameMaxLengthException(firstName);


        FirstName = firstName;
    }

    public void SetLastName(string lastName)
    {
        if (string.IsNullOrEmpty(lastName))
            throw new LastNameNullOrEmptyException(lastName);
        if (lastName.Length < UserConstants.LastNameMinLength)
            throw new LastNameMinLengthException(lastName);
        if (lastName.Length > UserConstants.LastNameMaxLength)
            throw new LastNameMaxLengthException(lastName);

        LastName = lastName;
    }

    public void SetAddress(string address)
    {
        if (string.IsNullOrEmpty(address))
            throw new AddressNullOrEmptyException(address);
        if (address.Length < UserConstants.AddressMinLength)
            throw new AddressMinLengthException(address);
        if (address.Length > UserConstants.AddressMaxLength)
            throw new AddressMaxLengthException(address);

        Address = address;
    }

    public void SetCity(string city)
    {
        if (string.IsNullOrEmpty(city))
            throw new CityNullOrEmptyException(city);
        if (city.Length < UserConstants.CityMinLength)
            throw new CityMinLengthException(city);
        if (city.Length > UserConstants.CityMaxLength)
            throw new CityMaxLengthException(city);

        City = city;
    }

    /// <param name="today">Hoy en el club: la fecha de nacimiento no puede ser posterior.</param>
    public void SetBirthDate(DateOnly birthDate, DateOnly today)
    {
        if (birthDate > today)
            throw new BirthDateInFutureException(birthDate);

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
        if (!MailAddress.TryCreate(email, out var mailAddress) || mailAddress.Address != email)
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
}
