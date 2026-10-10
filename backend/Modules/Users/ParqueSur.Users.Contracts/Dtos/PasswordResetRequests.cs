namespace ParqueSur.Users.Contracts.Dtos;

public record ForgotPasswordRequest(string Email);

/// <param name="Token">El que llegó en el enlace del email.</param>
public record ResetPasswordRequest(string Token, string NewPassword);
