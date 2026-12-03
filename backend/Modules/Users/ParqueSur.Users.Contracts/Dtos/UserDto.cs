using ParqueSur.Shared.Enums;

namespace ParqueSur.Users.Contracts.Dtos;

public record UserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Address,
    string City,
    DateOnly BirthDate,
    Gender Gender,
    string PhoneNumber,
    DateTime? WhatsAppConsentAt = null,
    DateTime? PrivacyPolicyAcceptedAt = null);
