namespace ParqueSur.Users.Contracts.Dtos;

public record CreateUserRequest(
    string FirstName,
    string LastName,
    string Address,
    string City,
    DateOnly BirthDate,
    string Email,
    string PhoneNumber,
    string Password);
