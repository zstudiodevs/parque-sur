namespace ParqueSur.Members.Domain.Constants;

internal static class MembershipConstants
{
    /// <summary>Los menores sin cuenta deben tener menos de esta edad (real) al darse de alta.</summary>
    public const int DependentMaxAge = 15;
    /// <summary>Edad mínima del titular de un plan familiar.</summary>
    public const int FamilyHolderMinAge = 18;
    public const int RejectionReasonMaxLength = 500;
}
