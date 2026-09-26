namespace ParqueSur.Members.Domain.Entities;

/// <summary>Edad real (años cumplidos). La edad deportiva de las categorías es otra: ver Sports.Contracts.SportAge.</summary>
internal static class Age
{
    public static int On(DateOnly birthDate, DateOnly date)
    {
        var age = date.Year - birthDate.Year;
        return birthDate.AddYears(age) > date ? age - 1 : age;
    }
}
