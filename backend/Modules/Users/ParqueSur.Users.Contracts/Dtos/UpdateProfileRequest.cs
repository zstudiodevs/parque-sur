using ParqueSur.Shared.Enums;

namespace ParqueSur.Users.Contracts.Dtos;

public record UpdateProfileRequest(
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
    string PhoneNumber);
