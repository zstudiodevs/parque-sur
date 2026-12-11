using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;

namespace ParqueSur.Members.Domain.Entities;

/// <summary>
/// Tipo de socio con su cuota social. Agregado raíz de sus aranceles (mismas reglas que los de Sports).
/// El <see cref="Kind"/> no cambia después de crearlo: las afiliaciones existentes dependen de él. No se borra: se desactiva.
/// </summary>
internal class MembershipPlan
{
    private readonly List<PlanFee> fees = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public PlanKind Kind { get; private set; }
    public string? Description { get; private set; }
    /// <summary>Se ofrece en la autogestión. Los no públicos (p. ej. "Personal bonificado") solo los asigna un Admin.</summary>
    public bool IsPublic { get; private set; } = true;
    /// <summary>
    /// La cuota social no se cobra: su monto es informativo (p. ej. "Secretaría"). Nunca es público: solo lo asigna el
    /// personal del club. Los aranceles de los deportes no bonificados se siguen cobrando.
    /// </summary>
    public bool IsBonified { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<PlanFee> Fees => fees;

    private MembershipPlan() { }
    public static MembershipPlan Create(string name, PlanKind kind, string? description, bool isPublic, bool isBonified)
    {
        if (!Enum.IsDefined(kind))
            throw new PlanKindInvalidException(kind);

        MembershipPlan plan = new() { Kind = kind };
        plan.SetName(name);
        plan.SetDescription(description);
        plan.SetVisibility(isPublic, isBonified);
        return plan;
    }

    /// <summary>
    /// Si se ofrece en la autogestión y si la cuota social se cobra. Un plan bonificado nunca es público. Cambiarlo solo
    /// afecta a las cuotas que se generen después (las emitidas no cambian).
    /// </summary>
    public void SetVisibility(bool isPublic, bool isBonified)
    {
        if (isPublic && isBonified)
            throw new BonifiedPlanCannotBePublicException(isPublic);

        IsPublic = isPublic;
        IsBonified = isBonified;
    }

    public void SetName(string name)
    {
        name = name?.Trim() ?? string.Empty;
        if (name.Length == 0)
            throw new PlanNameNullOrEmptyException(name);
        if (name.Length < PlanConstants.NameMinLength)
            throw new PlanNameMinLengthException(name);
        if (name.Length > PlanConstants.NameMaxLength)
            throw new PlanNameMaxLengthException(name);

        Name = name;
    }

    public void SetDescription(string? description)
    {
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (description?.Length > PlanConstants.DescriptionMaxLength)
            throw new PlanDescriptionMaxLengthException(description);

        Description = description;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public PlanFee? FindFee(Guid feeId) => fees.SingleOrDefault(f => f.Id == feeId);

    /// <summary>Cuota vigente en <paramref name="date"/>: la última que empezó en esa fecha o antes.</summary>
    public PlanFee? FeeAt(DateOnly date) => fees.Where(f => f.ValidFrom <= date).MaxBy(f => f.ValidFrom);

    public PlanFee AddFee(decimal amount, DateOnly validFrom)
    {
        var latest = fees.MaxBy(f => f.ValidFrom);
        if (latest is not null && validFrom <= latest.ValidFrom)
            throw new PlanFeeValidFromException(validFrom);

        var fee = PlanFee.Create(Id, amount, validFrom);
        fees.Add(fee);
        return fee;
    }

    public void RemoveFee(PlanFee fee, DateOnly today)
    {
        if (fee.ValidFrom <= today)
            throw new PlanFeeNotRemovableException(fee.ValidFrom);

        fees.Remove(fee);
    }
}
