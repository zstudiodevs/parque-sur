using Microsoft.AspNetCore.Identity;
using ParqueSur.Users.Domain.Entities;

namespace ParqueSur.Users.Persistence.Identity;

/// <summary>
/// Requisitos de la contraseña: una mayúscula, una minúscula, un número y un símbolo (el largo lo sigue validando
/// el <see cref="PasswordValidator{TUser}"/> de Identity).
/// </summary>
/// <remarks>
/// Reemplaza los de Identity, que solo conocen las letras sin tilde: para Identity la "ñ" era un símbolo y no una
/// minúscula. Acá cualquier letra (ñ, á, ü…) es letra, con su mayúscula y su minúscula; símbolo es todo lo que no es
/// letra ni número (el "_", el espacio…). Usa los mismos errores de Identity (código y mensaje). Espejo de
/// <c>PASSWORD_RULES</c> del frontend.
/// </remarks>
internal sealed class ClubPasswordValidator(IdentityErrorDescriber describer) : IPasswordValidator<User>
{
    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user, string? password)
    {
        password ??= string.Empty;
        var errors = new List<IdentityError>();

        if (!password.Any(char.IsAsciiDigit))
            errors.Add(describer.PasswordRequiresDigit());
        if (!password.Any(char.IsLower))
            errors.Add(describer.PasswordRequiresLower());
        if (!password.Any(char.IsUpper))
            errors.Add(describer.PasswordRequiresUpper());
        if (password.All(char.IsLetterOrDigit))
            errors.Add(describer.PasswordRequiresNonAlphanumeric());

        return Task.FromResult(errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed([.. errors]));
    }
}
