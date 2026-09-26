namespace ParqueSur.Users.Contracts.Dtos;

public record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string Address,
    string City,
    DateOnly BirthDate,
    string PhoneNumber);
