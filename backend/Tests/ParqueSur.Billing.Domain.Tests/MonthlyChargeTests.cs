using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Domain.Constants;
using ParqueSur.Billing.Domain.Entities;
using ParqueSur.Billing.Domain.Exceptions;

namespace ParqueSur.Billing.Domain.Tests;

public class MonthlyChargeTests
{
    private static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly September = new(2026, 9, 1);
    private static readonly Guid AdminId = Guid.NewGuid();

    internal static MonthlyCharge Create(DateOnly? month = null, params decimal[] amounts) =>
        MonthlyCharge.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            month ?? September,
            (amounts.Length == 0 ? [30000m, 12000m] : amounts)
                .Select((a, i) => (i == 0 ? ChargeLineKind.Plan : ChargeLineKind.Sport, i == 0 ? "Cuota social · Individual" : $"Hockey · Socio {i}", a)),
            createdByUserId: null);

    [Fact]
    public void Create_CopiesTheLinesInOrder_TotalAndDueDateOnThe10th()
    {
        var charge = Create();

        Assert.Equal((42000m, 0m, ChargeStatus.Pending, new DateOnly(2026, 9, 10), September),
            (charge.Total, charge.PaidAmount, charge.Status, charge.DueDate, charge.Month));
        Assert.Equal([ChargeLineKind.Plan, ChargeLineKind.Sport], charge.Lines.OrderBy(l => l.Position).Select(l => l.Kind));
        Assert.All(charge.Lines, l => Assert.Equal(charge.Id, l.ChargeId));
        Assert.Equal(42000m, charge.Balance);
    }

    [Fact]
    public void Create_DueDay_Is10() => Assert.Equal(10, BillingConstants.DueDay);

    [Fact]
    public void Create_NotFirstDayOfMonth_Throws() =>
        Assert.Throws<BillingMonthInvalidException>(() => Create(new DateOnly(2026, 9, 2)));

    [Fact]
    public void Create_ZeroTotal_IsPaid()
    {
        var charge = Create(null, 0m);

        Assert.Equal((0m, ChargeStatus.Paid), (charge.Total, charge.Status));
        Assert.False(charge.IsOverdueOn(new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void Create_NegativeAmount_Throws() =>
        Assert.Throws<ChargeLineAmountNegativeException>(() => Create(null, -1m));

    [Fact]
    public void Create_AmountWithMoreThan2Decimals_Throws() =>
        Assert.Throws<AmountPrecisionException>(() => Create(null, 10.001m));

    [Fact]
    public void Create_LineDescription_TrimmedRequiredAndLimited()
    {
        static MonthlyCharge WithDescription(string description) =>
            MonthlyCharge.Create(Guid.NewGuid(), Guid.NewGuid(), September, [(ChargeLineKind.Plan, description, 10m)], null);

        Assert.Equal("Cuota", WithDescription("  Cuota ").Lines.Single().Description);
        Assert.Equal(BillingConstants.LineDescriptionMaxLength,
            WithDescription(new string('a', BillingConstants.LineDescriptionMaxLength)).Lines.Single().Description.Length);
        Assert.Throws<ChargeLineDescriptionNullOrEmptyException>(() => WithDescription(" "));
        Assert.Throws<ChargeLineDescriptionMaxLengthException>(() => WithDescription(new string('a', BillingConstants.LineDescriptionMaxLength + 1)));
    }

    [Fact]
    public void IsOverdue_AfterTheDueDate_WhileThereIsBalance()
    {
        var charge = Create();

        Assert.False(charge.IsOverdueOn(new DateOnly(2026, 9, 10)));
        Assert.True(charge.IsOverdueOn(new DateOnly(2026, 9, 11)));

        charge.Apply(42000m);
        Assert.False(charge.IsOverdueOn(new DateOnly(2026, 9, 11)));
    }

    [Fact]
    public void Apply_Partial_ThenFull_CapsAtTheBalance()
    {
        var charge = Create();

        Assert.Equal(10000m, charge.Apply(10000m));
        Assert.Equal((ChargeStatus.PartiallyPaid, 32000m), (charge.Status, charge.Balance));

        Assert.Equal(32000m, charge.Apply(50000m));
        Assert.Equal((ChargeStatus.Paid, 0m, 42000m), (charge.Status, charge.Balance, charge.PaidAmount));
    }

    [Fact]
    public void Revert_GivesBackThePayment()
    {
        var charge = Create();
        charge.Apply(42000m);

        charge.Revert(12000m);

        Assert.Equal((ChargeStatus.PartiallyPaid, 12000m), (charge.Status, charge.Balance));
        charge.Revert(30000m);
        Assert.Equal((ChargeStatus.Pending, 42000m), (charge.Status, charge.Balance));
    }

    [Fact]
    public void Void_WithReason_HasNoBalance()
    {
        var charge = Create();

        charge.Void(" Se dio de baja en agosto ", AdminId, Now);

        Assert.Equal((ChargeStatus.Voided, "Se dio de baja en agosto", AdminId, (DateTime?)Now, 0m),
            (charge.Status, charge.VoidReason, charge.VoidedByUserId, charge.VoidedAt, charge.Balance));
        Assert.False(charge.IsOverdueOn(new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void Void_WithPaymentsApplied_Throws()
    {
        var charge = Create();
        charge.Apply(1m);

        Assert.Throws<ChargeHasPaymentsException>(() => charge.Void("Error", AdminId, Now));
    }

    [Fact]
    public void Void_Twice_Throws_AndApplyOnVoided_Throws()
    {
        var charge = Create();
        charge.Void("Error", AdminId, Now);

        Assert.Throws<ChargeVoidedException>(() => charge.Void("Error", AdminId, Now));
        Assert.Throws<ChargeVoidedException>(() => charge.Apply(1m));
    }

    [Fact]
    public void Void_Reason_RequiredAndLimited()
    {
        Assert.Throws<VoidReasonNullOrEmptyException>(() => Create().Void(" ", AdminId, Now));
        Assert.Throws<VoidReasonMaxLengthException>(() => Create().Void(new string('a', BillingConstants.VoidReasonMaxLength + 1), AdminId, Now));
        Create().Void(new string('a', BillingConstants.VoidReasonMaxLength), AdminId, Now);
    }

    [Fact]
    public void MarkReminded_SetsTheInstant()
    {
        var charge = Create();

        charge.MarkReminded(Now);

        Assert.Equal(Now, charge.ReminderSentAt);
    }

    [Fact]
    public void BillingPeriod_RequiresFirstDayOfMonth()
    {
        var period = BillingPeriod.Create(September, 3, Now);

        Assert.Equal((September, 3, Now), (period.Month, period.ChargeCount, period.GeneratedAt));
        Assert.Throws<BillingMonthInvalidException>(() => BillingPeriod.Create(new DateOnly(2026, 9, 15), 0, Now));
    }
}
