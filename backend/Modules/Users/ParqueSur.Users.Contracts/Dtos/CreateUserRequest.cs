using ParqueSur.Shared.Enums;

namespace ParqueSur.Users.Contracts.Dtos;

public record CreateUserRequest(
    string FirstName,
    string LastName,
    string Street,
    // De 1 a 6 dígitos, o "S/N".
    string StreetNumber,
    // Piso y departamento (opcional).
    string? Unit,
    string City,
    DateOnly BirthDate,
    Gender Gender,
    string Email,
    string PhoneNumber,
    string Password,
    // La API rechaza el registro sin aceptar la política de privacidad y los términos
    bool AcceptPrivacyPolicy = false);
