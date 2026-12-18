using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Domain.Constants;
using ParqueSur.Billing.Domain.Entities;
using ParqueSur.Billing.Domain.Exceptions;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Billing.Domain.Tests;

public class PaymentTests
{
    private static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 9, 27);
    private static readonly Guid AdminId = Guid.NewGuid();
    private static readonly Guid MembershipId = Guid.NewGuid();

    /// <summary>Julio, agosto y septiembre de 10.000 cada una (la de agosto con 4.000 ya pagados).</summary>
    private static List<MonthlyCharge> Charges()
    {
        List<MonthlyCharge> charges =
        [
            Charge(new DateOnly(2026, 9, 1)),
            Charge(new DateOnly(2026, 7, 1)),
            Charge(new DateOnly(2026, 8, 1)),
        ];
        charges[2].Apply(4000m);
        return charges;
    }

    private static MonthlyCharge Charge(DateOnly month) =>
        MonthlyCharge.Create(MembershipId, Guid.NewGuid(), month, [(ChargeLineKind.Plan, "Cuota social · Individual", 10000m)], null);

    private static Payment Register(decimal amount, IEnumerable<MonthlyCharge> charges, DateOnly? paidOn = null, string? note = null,
        PaymentMethod method = PaymentMethod.Cash) =>
        Payment.Register(MembershipId, amount, method, paidOn ?? Today, note, AdminId, charges, Today, Now);

    [Fact]
    public void Register_AppliesFromTheOldestCharge()
    {
        var charges = Charges();

        var payment = Register(18000m, charges, note: " Efectivo en secretaría ");

        // Julio completa (10.000) y lo que faltaba de agosto (6.000); a septiembre, 2.000
        var byMonth = charges.ToDictionary(c => c.Month.Month);
        Assert.Equal((ChargeStatus.Paid, ChargeStatus.Paid, ChargeStatus.PartiallyPaid),
            (byMonth[7].Status, byMonth[8].Status, byMonth[9].Status));
        Assert.Equal(8000m, byMonth[9].Balance);
        Assert.Equal(
            [(byMonth[7].Id, 10000m), (byMonth[8].Id, 6000m), (byMonth[9].Id, 2000m)],
            payment.Allocations.Select(a => (a.ChargeId, a.Amount)));
        Assert.Equal((PaymentStatus.Active, 18000m, "Efectivo en secretaría", AdminId, Now, Today),
            (payment.Status, payment.Amount, payment.Note, payment.RegisteredByUserId, payment.RegisteredAt, payment.PaidOn));
    }

    [Fact]
    public void Register_ExactBalance_LeavesEverythingPaid()
    {
        var charges = Charges();

        Register(26000m, charges);

        Assert.All(charges, c => Assert.Equal(ChargeStatus.Paid, c.Status));
    }

    [Fact]
    public void Register_MoreThanTheBalance_Throws()
    {
        var charges = Charges();

        var ex = Assert.Throws<PaymentExceedsBalanceException>(() => Register(26000.01m, charges));

        Assert.Equal(26000m, ex.Balance);
        Assert.Equal(4000m, charges.Sum(c => c.PaidAmount));
    }

    [Fact]
    public void Register_IgnoresVoidedAndOtherMembershipsCharges()
    {
        var voided = Charge(new DateOnly(2026, 6, 1));
        voided.Void("Error", AdminId, Now);
        var other = MonthlyCharge.Create(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 5, 1), [(ChargeLineKind.Plan, "Otra", 5000m)], null);
        var september = Charge(new DateOnly(2026, 9, 1));

        var payment = Register(10000m, [voided, other, september]);

        Assert.Equal(september.Id, Assert.Single(payment.Allocations).ChargeId);
        Assert.Equal(0m, other.PaidAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Register_AmountNotPositive_Throws(decimal amount) =>
        Assert.Throws<PaymentAmountNotPositiveException>(() => Register(amount, Charges()));

    [Fact]
    public void Register_AmountWithMoreThan2Decimals_Throws() =>
        Assert.Throws<AmountPrecisionException>(() => Register(10.005m, Charges()));

    [Fact]
    public void Register_FutureDate_Throws_PastDateIsAccepted()
    {
        Assert.Throws<PaymentDateInFutureException>(() => Register(100m, Charges(), Today.AddDays(1)));
        Assert.Equal(Today.AddDays(-20), Register(100m, Charges(), Today.AddDays(-20)).PaidOn);
    }

    [Fact]
    public void Register_InvalidMethod_Throws() =>
        Assert.Throws<PaymentMethodInvalidException>(() => Register(100m, Charges(), method: (PaymentMethod)9));

    [Fact]
    public void Register_Note_BlankIsNull_TooLongThrows()
    {
        Assert.Null(Register(100m, Charges(), note: "  ").Note);
        Assert.Throws<PaymentNoteMaxLengthException>(() => Register(100m, Charges(), note: new string('a', BillingConstants.NoteMaxLength + 1)));
    }

    [Fact]
    public void Void_GivesBackWhatWasApplied()
    {
        var charges = Charges();
        var payment = Register(18000m, charges);

        payment.Void(" Cheque rechazado ", AdminId, charges, Now);

        Assert.Equal((PaymentStatus.Voided, "Cheque rechazado", (Guid?)AdminId, (DateTime?)Now),
            (payment.Status, payment.VoidReason, payment.VoidedByUserId, payment.VoidedAt));
        Assert.Equal(26000m, charges.Sum(c => c.Balance));
        Assert.Equal(ChargeStatus.PartiallyPaid, charges.Single(c => c.Month.Month == 8).Status);
    }

    [Fact]
    public void Void_Twice_Throws()
    {
        var charges = Charges();
        var payment = Register(100m, charges);
        payment.Void("Error", AdminId, charges, Now);

        Assert.Throws<PaymentAlreadyVoidedException>(() => payment.Void("Error", AdminId, charges, Now));
    }

    [Fact]
    public void Void_WithoutReason_Throws()
    {
        var charges = Charges();

        Assert.Throws<VoidReasonNullOrEmptyException>(() => Register(100m, charges).Void("", AdminId, charges, Now));
    }

    [Fact]
    public void NoteAndVoidReason_WithMarkup_Throw()
    {
        Assert.Throws<MarkupNotAllowedException>(() => Register(100m, Charges(), note: "<img src=x>"));
        Assert.Throws<MarkupNotAllowedException>(() => Reasons.Require("<b>Error</b>"));
    }
}
