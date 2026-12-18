using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Text;
using ParqueSur.Sports.Domain.Constants;
using ParqueSur.Sports.Domain.Exceptions;

namespace ParqueSur.Sports.Domain.Entities;

/// <summary>
/// Agregado raíz del catálogo deportivo: sus categorías y aranceles solo se modifican a través de él,
/// para validar aquí la unicidad de categorías y el orden de los aranceles. No se borra: se desactiva.
/// </summary>
internal class Sport
{
    private readonly List<Category> categories = [];
    private readonly List<SportFee> fees = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<Category> Categories => categories;
    public IReadOnlyCollection<SportFee> Fees => fees;

    private Sport() { }
    public static Sport Create(string name)
    {
        Sport sport = new();
        sport.SetName(name);
        return sport;
    }

    public void SetName(string name)
    {
        name = TextRules.Label(name);
        if (name.Length == 0)
            throw new SportNameNullOrEmptyException(name);
        if (name.Length < SportConstants.NameMinLength)
            throw new SportNameMinLengthException(name);
        if (name.Length > SportConstants.NameMaxLength)
            throw new SportNameMaxLengthException(name);

        Name = name;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public Category? FindCategory(Guid categoryId) => categories.SingleOrDefault(c => c.Id == categoryId);

    public Category AddCategory(string name, CategoryGender gender, int? minAge, int? maxAge)
    {
        EnsureUniqueCategory(name, gender, exceptId: null);

        var category = Category.Create(Id, name, gender, minAge, maxAge);
        categories.Add(category);
        return category;
    }

    public void UpdateCategory(Category category, string name, CategoryGender gender, int? minAge, int? maxAge)
    {
        EnsureUniqueCategory(name, gender, exceptId: category.Id);

        category.SetName(name);
        category.SetAgeRule(gender, minAge, maxAge);
    }

    public SportFee? FindFee(Guid feeId) => fees.SingleOrDefault(f => f.Id == feeId);

    /// <summary>Arancel vigente en <paramref name="date"/>: el último que empezó en esa fecha o antes.</summary>
    public SportFee? FeeAt(DateOnly date) => fees.Where(f => f.ValidFrom <= date).MaxBy(f => f.ValidFrom);

    public SportFee AddFee(decimal amount, DateOnly validFrom)
    {
        var latest = fees.MaxBy(f => f.ValidFrom);
        if (latest is not null && validFrom <= latest.ValidFrom)
            throw new SportFeeValidFromException(validFrom);

        var fee = SportFee.Create(Id, amount, validFrom);
        fees.Add(fee);
        return fee;
    }

    public void RemoveFee(SportFee fee, DateOnly today)
    {
        if (fee.ValidFrom <= today)
            throw new SportFeeNotRemovableException(fee.ValidFrom);

        fees.Remove(fee);
    }

    private void EnsureUniqueCategory(string name, CategoryGender gender, Guid? exceptId)
    {
        if (categories.Any(c => c.Id != exceptId && c.Matches(name ?? string.Empty, gender)))
            throw new CategoryDuplicateException(name ?? string.Empty);
    }
}
