namespace ParqueSur.Users.Contracts.Dtos;

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);
