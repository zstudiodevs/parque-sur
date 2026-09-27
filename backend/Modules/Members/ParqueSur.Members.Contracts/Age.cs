namespace ParqueSur.Members.Contracts;

/// <summary>Edad real (años cumplidos). La edad deportiva de las categorías es otra: ver Sports.Contracts.SportAge.</summary>
public static class Age
{
    public static int On(DateOnly birthDate, DateOnly date)
    {
        var age = date.Year - birthDate.Year;
        return birthDate.AddYears(age) > date ? age - 1 : age;
    }
}
