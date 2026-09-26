namespace ParqueSur.Sports.Domain.Constants;

internal static class CategoryConstants
{
    public const int NameMinLength = 2;
    public const int NameMaxLength = 50;
    public const int AgeMin = 0;
    public const int AgeMax = 99;
    /// <summary>Edad deportiva máxima (inclusive) de una categoría mixta: a partir de ahí se separan por género.</summary>
    public const int MixedMaxAge = 10;
}
