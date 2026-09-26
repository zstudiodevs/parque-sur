namespace ParqueSur.Users.Contracts.Dtos;

public record UserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Address,
    string City,
    DateOnly BirthDate,
    string PhoneNumber);
