using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Exceptions;
using static ParqueSur.Members.Domain.Tests.TestData;

namespace ParqueSur.Members.Domain.Tests;

public class MembershipPlanTests
{
    private static MembershipPlan Create(
        string name = "Grupo familiar", PlanKind kind = PlanKind.Family, string? description = null, bool isPublic = true,
        bool isBonified = false) =>
        MembershipPlan.Create(name, kind, description, isPublic, isBonified);

    [Fact]
    public void Create_SetsDataAndStartsActive()
    {
        var plan = Create(name: " Individual ", kind: PlanKind.Individual, description: " Un socio ", isPublic: false);

        Assert.Equal("Individual", plan.Name);
        Assert.Equal(PlanKind.Individual, plan.Kind);
        Assert.Equal("Un socio", plan.Description);
        Assert.False(plan.IsPublic);
        Assert.False(plan.IsBonified);
        Assert.True(plan.IsActive);
    }

    [Fact]
    public void Create_Bonified_IsNotPublic()
    {
        var plan = Create(name: "Secretaría", kind: PlanKind.Individual, isPublic: false, isBonified: true);

        Assert.True(plan.IsBonified);
        Assert.False(plan.IsPublic);
    }

    [Fact]
    public void Create_BonifiedAndPublic_Throws() =>
        Assert.Throws<BonifiedPlanCannotBePublicException>(() => Create(isPublic: true, isBonified: true));

    [Fact]
    public void SetVisibility_ChangesBothFlags()
    {
        var plan = Create(isPublic: true);

        plan.SetVisibility(isPublic: false, isBonified: true);
        Assert.False(plan.IsPublic);
        Assert.True(plan.IsBonified);

        plan.SetVisibility(isPublic: true, isBonified: false);
        Assert.True(plan.IsPublic);
        Assert.False(plan.IsBonified);
    }

    [Fact]
    public void SetVisibility_BonifiedAndPublic_ThrowsAndKeepsValues()
    {
        var plan = Create(isPublic: false, isBonified: true);

        Assert.Throws<BonifiedPlanCannotBePublicException>(() => plan.SetVisibility(isPublic: true, isBonified: true));

        Assert.False(plan.IsPublic);
        Assert.True(plan.IsBonified);
    }

    [Fact]
    public void Create_InvalidKind_Throws() =>
        Assert.Throws<PlanKindInvalidException>(() => Create(kind: (PlanKind)99));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_EmptyName_Throws(string? name) =>
        Assert.Throws<PlanNameNullOrEmptyException>(() => Create(name: name!));

    [Fact]
    public void Create_NameTooShort_Throws() =>
        Assert.Throws<PlanNameMinLengthException>(() => Create(name: new string('a', PlanConstants.NameMinLength - 1)));

    [Fact]
    public void Create_NameTooLong_Throws() =>
        Assert.Throws<PlanNameMaxLengthException>(() => Create(name: new string('a', PlanConstants.NameMaxLength + 1)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetDescription_Blank_IsNull(string? description)
    {
        var plan = Create(description: "Algo");

        plan.SetDescription(description);

        Assert.Null(plan.Description);
    }

    [Fact]
    public void SetDescription_TooLong_Throws() =>
        Assert.Throws<PlanDescriptionMaxLengthException>(() => Create(description: new string('a', PlanConstants.DescriptionMaxLength + 1)));

    [Fact]
    public void SetDescription_AtMaxLength_Succeeds() =>
        Assert.Equal(PlanConstants.DescriptionMaxLength, Create(description: new string('a', PlanConstants.DescriptionMaxLength)).Description!.Length);

    [Fact]
    public void DeactivateAndActivate_ToggleIsActive()
    {
        var plan = Create();

        plan.Deactivate();
        Assert.False(plan.IsActive);

        plan.Activate();
        Assert.True(plan.IsActive);
    }

    // --- Cuotas ----------------------------------------------------------------------------------

    [Fact]
    public void AddFee_ZeroAmount_Succeeds() =>
        Assert.Equal(0, Create().AddFee(0, Today).Amount);

    [Fact]
    public void AddFee_NegativeAmount_Throws() =>
        Assert.Throws<PlanFeeAmountNegativeException>(() => Create().AddFee(-1, Today));

    [Fact]
    public void AddFee_MoreThanTwoDecimals_Throws() =>
        Assert.Throws<PlanFeeAmountPrecisionException>(() => Create().AddFee(10.001m, Today));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddFee_NotAfterLatest_Throws(int daysFromLatest)
    {
        var plan = Create();
        plan.AddFee(1000, Today);

        Assert.Throws<PlanFeeValidFromException>(() => plan.AddFee(1500, Today.AddDays(daysFromLatest)));
    }

    [Fact]
    public void FeeAt_ReturnsLatestStartedOnOrBeforeDate()
    {
        var plan = Create();
        var first = plan.AddFee(1000, Today.AddMonths(-1));
        var second = plan.AddFee(1500, Today.AddDays(1));

        Assert.Null(plan.FeeAt(Today.AddMonths(-1).AddDays(-1)));
        Assert.Same(first, plan.FeeAt(Today));
        Assert.Same(second, plan.FeeAt(Today.AddDays(1)));
        Assert.Same(second, plan.FindFee(second.Id));
    }

    [Fact]
    public void RemoveFee_NotStarted_Removes()
    {
        var plan = Create();
        var fee = plan.AddFee(1000, Today.AddDays(1));

        plan.RemoveFee(fee, Today);

        Assert.Empty(plan.Fees);
    }

    [Fact]
    public void RemoveFee_StartingToday_Throws()
    {
        var plan = Create();
        var fee = plan.AddFee(1000, Today);

        Assert.Throws<PlanFeeNotRemovableException>(() => plan.RemoveFee(fee, Today));
    }

    [Fact]
    public void Create_WithMarkupOrLinks_Throws()
    {
        Assert.Throws<MarkupNotAllowedException>(() => Create(name: "<b>Plan</b>"));
        Assert.Throws<LinkNotAllowedException>(() => Create(name: "Plan sitio.com"));
        Assert.Throws<MarkupNotAllowedException>(() => Create(description: "Ver <a href=x>"));
    }
}
