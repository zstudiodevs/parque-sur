using ParqueSur.Shared.Enums;

namespace ParqueSur.Users.Contracts.Dtos;

public record CreateUserRequest(
    string FirstName,
    string LastName,
    string Address,
    string City,
    DateOnly BirthDate,
    Gender Gender,
    string Email,
    string PhoneNumber,
    string Password,
    // La API rechaza el registro sin aceptar la política de privacidad y los términos
    bool AcceptPrivacyPolicy = false);
