namespace ParqueSur.Users.Domain.Constants;

internal static class UserConstants
{
    public const int FirstNameMinLength = 3;
    public const int FirstNameMaxLength = 50;
    public const int LastNameMinLength = 3;
    public const int LastNameMaxLength = 50;
    public const int StreetMinLength = 3;
    public const int StreetMaxLength = 100;
    /// <summary>Hasta 6 dígitos, o "S/N".</summary>
    public const int StreetNumberMaxLength = 6;
    public const int UnitMaxLength = 20;
    public const int CityMinLength = 3;
    public const int CityMaxLength = 50;
    public const int EmailMaxLength = 255;
    public static readonly char[] EmailForbiddenCharacters = ['"', '<', '>', '(', ')', '[', ']', '\\', ',', ';', ':'];
    public const int PhoneNumberMinLength = 5;
    public const int PhoneNumberMaxLength = 20;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 100;
    /// <summary>Una fecha de nacimiento anterior es un error de tipeo (p. ej. el año 1234).</summary>
    public static readonly DateOnly MinBirthDate = new(1900, 1, 1);
}
