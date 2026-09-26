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
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; private set; } = null;
    public DateTime? LastLoginAt { get; private set; } = null;
    public UserStatus Status { get; private set; } = UserStatus.None;

    private User() { }
    public static User Create(string firstName, string lastName, string address, string city, DateOnly birthDate, Gender gender, string email, string phoneNumber)
    {
        User user = new();
        user.SetFirstName(firstName);
        user.SetLastName(lastName);
        user.SetAddress(address);
        user.SetCity(city);
        user.SetBirthDate(birthDate);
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
        Touch();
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
        Touch();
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
        Touch();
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
        Touch();
    }

    public void SetBirthDate(DateOnly birthDate)
    {
        if (birthDate > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new BirthDateInFutureException(birthDate);

        BirthDate = birthDate;
        Touch();
    }

    public void SetGender(Gender gender)
    {
        if (!Enum.IsDefined(gender))
            throw new GenderInvalidException(gender);

        Gender = gender;
        Touch();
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
        Touch();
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
        Touch();
    }

    public void Activate()
    {
        EnsureNotDeleted();

        Status = UserStatus.Active;
        Touch();
    }

    public void Deactivate()
    {
        EnsureNotDeleted();

        Status = UserStatus.Inactive;
        Touch();
    }

    public void Delete()
    {
        EnsureNotDeleted();

        Status = UserStatus.Deleted;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }

    public void RegisterLogin()
    {
        LastLoginAt = DateTime.UtcNow;
    }

    private void EnsureNotDeleted()
    {
        if (Status == UserStatus.Deleted)
            throw new UserDeletedException(Id);
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    [GeneratedRegex(@"^\+?[0-9]+$")]
    private static partial Regex PhoneNumberRegex();
}
