using ParqueSur.Shared.Enums;

namespace ParqueSur.Users.Contracts.Dtos;

public record UserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    // "Ciudad - Calle 123 - Dpto", para mostrar.
    string Address,
    string City,
    string Street,
    // null en las cuentas anteriores a la dirección por partes: su dirección vieja está en Street.
    string? StreetNumber,
    string? Unit,
    DateOnly BirthDate,
    Gender Gender,
    string PhoneNumber,
    DateTime? WhatsAppConsentAt = null,
    DateTime? PrivacyPolicyAcceptedAt = null);
