using ParqueSur.Shared.Enums;

namespace ParqueSur.Users.Contracts.Dtos;

public record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string Address,
    string City,
    DateOnly BirthDate,
    Gender Gender,
    string PhoneNumber);
