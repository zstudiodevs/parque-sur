namespace ParqueSur.Billing.Domain.Constants;

internal static class BillingConstants
{
    /// <summary>Día del mes en que vence la cuota (se paga en los primeros 10 días).</summary>
    public const int DueDay = 10;

    public const int AmountPrecision = 18;
    public const int AmountScale = 2;
    public const int LineDescriptionMaxLength = 150;
    public const int NoteMaxLength = 200;
    public const int VoidReasonMaxLength = 200;
    public const int EnumMaxLength = 20;
}
