namespace ParqueSur.Sports.Contracts;

/// <summary>
/// Edad deportiva: la edad que la persona cumple en el año (edad al 31/12), como en las federaciones.
/// Es la que se compara con MinAge/MaxAge de las categorías.
/// </summary>
public static class SportAge
{
    public static int For(DateOnly birthDate, int year) => year - birthDate.Year;
}
