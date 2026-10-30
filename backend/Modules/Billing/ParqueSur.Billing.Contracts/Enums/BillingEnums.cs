namespace ParqueSur.Billing.Contracts.Enums;

/// <summary>Estado de la cuota de un mes: pendiente, con un pago parcial, pagada o anulada por un Admin.</summary>
public enum ChargeStatus
{
    Pending = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Voided = 4,
}

/// <summary>De dónde sale un renglón de la cuota: la cuota social del plan o el arancel de un deporte.</summary>
public enum ChargeLineKind
{
    Plan = 1,
    Sport = 2,
}

public enum PaymentMethod
{
    Cash = 1,
    Transfer = 2,
    Other = 3,
}

public enum PaymentStatus
{
    Active = 1,
    Voided = 2,
}
