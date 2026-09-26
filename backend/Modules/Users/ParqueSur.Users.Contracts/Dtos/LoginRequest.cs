namespace ParqueSur.Users.Contracts.Dtos;

public record LoginRequest(
    string Email,
    string Password);
