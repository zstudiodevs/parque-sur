using ParqueSur.Shared.Enums;
using ParqueSur.Sports.Domain.Constants;
using ParqueSur.Sports.Domain.Exceptions;

namespace ParqueSur.Sports.Domain.Entities;

/// <summary>
/// Categoría de un deporte. Las edades son edades deportivas (edad al 31/12 del año); sin límite si son null.
/// Se crea y modifica solo a través de <see cref="Sport"/>, que valida la unicidad del nombre.
/// </summary>
internal class Category
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SportId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public CategoryGender Gender { get; private set; }
    public int? MinAge { get; private set; }
    public int? MaxAge { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private Category() { }
    internal static Category Create(Guid sportId, string name, CategoryGender gender, int? minAge, int? maxAge)
    {
        Category category = new() { SportId = sportId };
        category.SetName(name);
        category.SetAgeRule(gender, minAge, maxAge);
        return category;
    }

    public void SetName(string name)
    {
        name = name?.Trim() ?? string.Empty;
        if (name.Length == 0)
            throw new CategoryNameNullOrEmptyException(name);
        if (name.Length < CategoryConstants.NameMinLength)
            throw new CategoryNameMinLengthException(name);
        if (name.Length > CategoryConstants.NameMaxLength)
            throw new CategoryNameMaxLengthException(name);

        Name = name;
        Touch();
    }

    /// <summary>Género y rango de edad se validan juntos: una categoría mixta depende de su edad máxima.</summary>
    public void SetAgeRule(CategoryGender gender, int? minAge, int? maxAge)
    {
        if (!Enum.IsDefined(gender))
            throw new CategoryGenderInvalidException(gender);
        EnsureAgeInRange(minAge);
        EnsureAgeInRange(maxAge);
        if (minAge is not null && maxAge is not null && minAge > maxAge)
            throw new CategoryAgeRangeException(minAge.Value, maxAge.Value);
        if (gender == CategoryGender.Mixed && (maxAge is null || maxAge > CategoryConstants.MixedMaxAge))
            throw new MixedCategoryMaxAgeException(maxAge);

        Gender = gender;
        MinAge = minAge;
        MaxAge = maxAge;
        Touch();
    }

    public void Activate()
    {
        IsActive = true;
        Touch();
    }

    public void Deactivate()
    {
        IsActive = false;
        Touch();
    }

    public bool AcceptsAge(int sportAge) =>
        (MinAge is null || sportAge >= MinAge) && (MaxAge is null || sportAge <= MaxAge);

    internal bool Matches(string name, CategoryGender gender) =>
        Gender == gender && string.Equals(Name, name.Trim(), StringComparison.OrdinalIgnoreCase);

    private static void EnsureAgeInRange(int? age)
    {
        if (age is < CategoryConstants.AgeMin or > CategoryConstants.AgeMax)
            throw new CategoryAgeOutOfRangeException(age.Value);
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
