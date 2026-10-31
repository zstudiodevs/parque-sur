using Microsoft.EntityFrameworkCore;
using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Billing.Persistence.Exceptions;

namespace ParqueSur.Billing.Persistence.Tests;

public class BillingRepositoryTests(BillingDatabaseFixture fixture) : BillingTest(fixture)
{
    // --- Generación del mes ------------------------------------------------------------------------

    [Fact]
    public async Task GeneratePeriod_CreatesTheChargesWithTheirLines_AndMarksTheMonth()
    {
        var first = NewCharge(planFee: 30000m, sportFee: 12000m);
        var second = NewCharge();

        Assert.Equal(2, await Billing(r => r.GeneratePeriod(September, [first, second], Ct)));

        Assert.True(await Billing(r => r.IsPeriodGenerated(September, Ct)));
        Assert.False(await Billing(r => r.IsPeriodGenerated(August, Ct)));
        var charge = Assert.Single((await Account(first.MembershipId)).Charges);
        Assert.Equal(("2026-09", new DateOnly(2026, 9, 10), 42000m, ChargeStatus.Pending), (charge.Month, charge.DueDate, charge.Total, charge.Status));
        Assert.Equal(first.Lines, charge.Lines);
        Assert.Null(await Db(db => db.Charges.Where(c => c.MembershipId == first.MembershipId).Select(c => c.CreatedByUserId).SingleAsync(Ct)));
    }

    [Fact]
    public async Task GeneratePeriod_Twice_GeneratesNothing()
    {
        await Billing(r => r.GeneratePeriod(September, [NewCharge()], Ct));

        Assert.Equal(0, await Billing(r => r.GeneratePeriod(September, [NewCharge()], Ct)));
        Assert.Equal(1, await Db(db => db.Charges.CountAsync(Ct)));
    }

    [Fact]
    public async Task GeneratePeriod_SkipsMembershipsThatAlreadyHaveTheCharge()
    {
        var manual = await WithCharges(NewCharge(), September);

        Assert.Equal(1, await Billing(r => r.GeneratePeriod(September, [manual, NewCharge()], Ct)));
        Assert.Single((await Account(manual.MembershipId)).Charges);
        Assert.Equal(1, await Db(db => db.Periods.Select(p => p.ChargeCount).SingleAsync(Ct)));
    }

    [Fact]
    public async Task GeneratePeriod_WithoutActiveMemberships_StillMarksTheMonth()
    {
        Assert.Equal(0, await Billing(r => r.GeneratePeriod(September, [], Ct)));

        Assert.True(await Billing(r => r.IsPeriodGenerated(September, Ct)));
    }

    // --- Cuotas a mano y anulación --------------------------------------------------------------------

    [Fact]
    public async Task CreateCharge_RecordsTheAdmin()
    {
        var charge = await WithCharges(NewCharge(), August);

        Assert.Equal(AdminId, await Db(db => db.Charges.Where(c => c.MembershipId == charge.MembershipId).Select(c => c.CreatedByUserId).SingleAsync(Ct)));
    }

    [Fact]
    public async Task CreateCharge_SameMonthTwice_Conflict()
    {
        var charge = await WithCharges(NewCharge(), August);

        await Assert.ThrowsAsync<ChargeAlreadyExistsException>(() => Billing(r => r.CreateCharge(August, charge, AdminId, Ct)));
    }

    [Fact]
    public async Task CreateCharge_AfterVoidingTheMonth_CanBeGeneratedAgain()
    {
        var charge = await WithCharges(NewCharge(), August);
        var chargeId = (await Account(charge.MembershipId)).Charges.Single().Id;
        Assert.Equal(charge.MembershipId, await Billing(r => r.VoidCharge(chargeId, "Monto equivocado", AdminId, Ct)));

        await Billing(r => r.CreateCharge(August, charge, AdminId, Ct));

        var account = await Account(charge.MembershipId);
        Assert.Equal([ChargeStatus.Pending, ChargeStatus.Voided], account.Charges.Select(c => c.Status).Order());
        Assert.Equal("Monto equivocado", account.Charges.Single(c => c.Status == ChargeStatus.Voided).VoidReason);
        Assert.Equal(10000m, account.Balance);
    }

    [Fact]
    public async Task VoidCharge_Unknown_NotFound() =>
        await Assert.ThrowsAsync<ChargeNotFoundException>(() => Billing(r => r.VoidCharge(Guid.NewGuid(), "x", AdminId, Ct)));

    // --- Estado de cuenta, pagos y deuda ----------------------------------------------------------

    [Fact]
    public async Task GetAccount_BalanceAndOverdue_NewestFirst()
    {
        // Hoy es 27/09: julio, agosto y septiembre (vence el 10/09) ya vencieron; octubre todavía no
        Fixture.Clock.SetUtcNow(new DateTime(2026, 10, 5, 15, 0, 0));
        var charge = await WithCharges(NewCharge(), July, August, September, new DateOnly(2026, 10, 1));

        var account = await Account(charge.MembershipId);

        Assert.Equal(["2026-10", "2026-09", "2026-08", "2026-07"], account.Charges.Select(c => c.Month));
        Assert.Equal([false, true, true, true], account.Charges.Select(c => c.IsOverdue));
        Assert.Equal((40000m, 30000m), (account.Balance, account.OverdueAmount));
    }

    [Fact]
    public async Task GetAccount_UnknownMembership_IsEmpty()
    {
        var account = await Account(Guid.NewGuid());

        Assert.Equal((0m, 0m), (account.Balance, account.OverdueAmount));
        Assert.Empty(account.Charges);
        Assert.Empty(account.Payments);
    }

    [Fact]
    public async Task RegisterPayment_AppliesToTheOldestCharges()
    {
        var charge = await WithCharges(NewCharge(), September, July, August);

        var paymentId = await Pay(charge.MembershipId, 15000m, new DateOnly(2026, 9, 20));

        var account = await Account(charge.MembershipId);
        Assert.Equal([ChargeStatus.Pending, ChargeStatus.PartiallyPaid, ChargeStatus.Paid], account.Charges.Select(c => c.Status));
        Assert.Equal((15000m, 15000m), (account.Balance, account.OverdueAmount));
        var payment = Assert.Single(account.Payments);
        Assert.Equal((paymentId, 15000m, new DateOnly(2026, 9, 20), PaymentMethod.Cash, PaymentStatus.Active),
            (payment.Id, payment.Amount, payment.PaidOn, payment.Method, payment.Status));
        Assert.Equal([("2026-07", 10000m), ("2026-08", 5000m)], payment.Allocations.Select(a => (a.Month, a.Amount)));
    }

    [Fact]
    public async Task RegisterPayment_WithoutDate_IsToday()
    {
        var charge = await WithCharges(NewCharge(), September);

        await Pay(charge.MembershipId, 100m);

        Assert.Equal(Fixture.Clock.Today, (await Account(charge.MembershipId)).Payments.Single().PaidOn);
    }

    [Fact]
    public async Task RegisterPayment_MoreThanOwed_FailsAndSavesNothing()
    {
        var charge = await WithCharges(NewCharge(), September);

        await Assert.ThrowsAsync<Domain.Exceptions.PaymentExceedsBalanceException>(() => Pay(charge.MembershipId, 10000.01m));

        Assert.Empty((await Account(charge.MembershipId)).Payments);
    }

    [Fact]
    public async Task VoidPayment_TheChargesAreOwedAgain()
    {
        var charge = await WithCharges(NewCharge(), August, September);
        var paymentId = await Pay(charge.MembershipId, 20000m);

        Assert.Equal(charge.MembershipId, await Billing(r => r.VoidPayment(paymentId, "Transferencia rechazada", AdminId, Ct)));

        var account = await Account(charge.MembershipId);
        Assert.Equal(20000m, account.Balance);
        Assert.All(account.Charges, c => Assert.Equal(ChargeStatus.Pending, c.Status));
        var payment = account.Payments.Single();
        Assert.Equal((PaymentStatus.Voided, "Transferencia rechazada"), (payment.Status, payment.VoidReason));
        Assert.Empty(payment.Allocations);
    }

    [Fact]
    public async Task VoidPayment_Unknown_NotFound() =>
        await Assert.ThrowsAsync<PaymentNotFoundException>(() => Billing(r => r.VoidPayment(Guid.NewGuid(), "x", AdminId, Ct)));

    [Fact]
    public async Task VoidCharge_WithPayments_Fails()
    {
        var charge = await WithCharges(NewCharge(), September);
        await Pay(charge.MembershipId, 100m);
        var chargeId = (await Account(charge.MembershipId)).Charges.Single().Id;

        await Assert.ThrowsAsync<Domain.Exceptions.ChargeHasPaymentsException>(() => Billing(r => r.VoidCharge(chargeId, "x", AdminId, Ct)));
    }

    // --- Deudores y resumen ------------------------------------------------------------------------

    [Fact]
    public async Task SearchDebtors_OnlyOverdue_OldestFirst_FilteredByCountAndHolder()
    {
        Fixture.Clock.SetUtcNow(new DateTime(2026, 10, 5, 15, 0, 0));
        var october = new DateOnly(2026, 10, 1);
        var threeMonths = await WithCharges(NewCharge(), July, August, September, october);
        var oneMonth = await WithCharges(NewCharge(planFee: 50000m), September, october);
        var upToDate = await WithCharges(NewCharge(), September, october);
        await Pay(upToDate.MembershipId, 10000m);
        // Debe octubre, que todavía no venció
        var notDueYet = await WithCharges(NewCharge(), october);

        var all = await Billing(r => r.SearchDebtors(1, null, 1, 10, Ct));

        Assert.Equal(2, all.Total);
        Assert.Equal([threeMonths.MembershipId, oneMonth.MembershipId], all.Items.Select(d => d.MembershipId));
        var first = all.Items[0];
        Assert.Equal((threeMonths.HolderUserId, 3, 30000m, new DateOnly(2026, 7, 10)),
            (first.HolderUserId, first.OverdueCount, first.OverdueAmount, first.OldestDueDate));
        // Todas las cuotas con saldo, la más vieja primero, también la de octubre que todavía no venció
        Assert.Equal(
            [("2026-07", true), ("2026-08", true), ("2026-09", true), ("2026-10", false)],
            first.PendingCharges.Select(c => (c.Month, c.IsOverdue)));
        Assert.All(first.PendingCharges, c => Assert.Equal(10000m, c.Balance));
        Assert.Equal(new DateOnly(2026, 10, 10), first.PendingCharges[^1].DueDate);

        Assert.Equal([threeMonths.MembershipId], (await Billing(r => r.SearchDebtors(2, null, 1, 10, Ct))).Items.Select(d => d.MembershipId));
        Assert.Equal([oneMonth.MembershipId],
            (await Billing(r => r.SearchDebtors(1, [oneMonth.HolderUserId, notDueYet.HolderUserId], 1, 10, Ct))).Items.Select(d => d.MembershipId));

        var secondPage = await Billing(r => r.SearchDebtors(1, null, 2, 1, Ct));
        Assert.Equal((2, oneMonth.MembershipId), (secondPage.Total, secondPage.Items.Single().MembershipId));
    }

    // --- Aviso de la cuota del mes ------------------------------------------------------------------

    [Fact]
    public async Task GetDueReminders_TheMonthWithBalance_WithThePreviousDebt_UntilRemindedOrDue()
    {
        Fixture.Clock.SetUtcNow(new DateTime(2026, 10, 2, 15, 0, 0, DateTimeKind.Utc));
        var october = new DateOnly(2026, 10, 1);
        var withDebt = await WithCharges(NewCharge(), August, September, october);
        await Pay(withDebt.MembershipId, 4000m);
        var upToDate = await WithCharges(NewCharge(planFee: 20000m), october);
        var paid = await WithCharges(NewCharge(), october);
        await Pay(paid.MembershipId, 10000m);
        // Otro mes: no se avisa
        await WithCharges(NewCharge(), September);

        var reminders = await Billing(r => r.GetDueReminders(october, Fixture.Clock.Today, Ct));

        Assert.Equal([withDebt.MembershipId, upToDate.MembershipId], reminders.Select(r => r.MembershipId));
        var first = reminders[0];
        Assert.Equal((withDebt.HolderUserId, "2026-10", new DateOnly(2026, 10, 10), 10000m), (first.HolderUserId, first.Month, first.DueDate, first.Balance));
        Assert.Equal([("2026-08", 6000m, true), ("2026-09", 10000m, true)], first.PreviousCharges.Select(c => (c.Month, c.Balance, c.IsOverdue)));
        Assert.Empty(reminders[1].PreviousCharges);

        await Fixture.Run<IBillingRepository>(r => r.MarkReminded([first.ChargeId], Ct));

        Assert.Equal([upToDate.MembershipId], (await Billing(r => r.GetDueReminders(october, Fixture.Clock.Today, Ct))).Select(r => r.MembershipId));
        Assert.NotNull((await Db(db => db.Charges.SingleAsync(c => c.Id == first.ChargeId, Ct))).ReminderSentAt);

        // Ya venció: no se avisa con un vencimiento pasado
        Fixture.Clock.SetUtcNow(new DateTime(2026, 10, 11, 15, 0, 0, DateTimeKind.Utc));
        Assert.Empty(await Billing(r => r.GetDueReminders(october, Fixture.Clock.Today, Ct)));
    }

    [Fact]
    public async Task GetStats_TheCurrentMonth()
    {
        var debtor = await WithCharges(NewCharge(), August);
        var paid = NewCharge(planFee: 30000m, sportFee: 12000m);
        var partial = NewCharge();
        await Billing(r => r.GeneratePeriod(September, [paid, partial, NewCharge(membershipId: debtor.MembershipId)], Ct));
        await Pay(paid.MembershipId, 42000m, new DateOnly(2026, 9, 5));
        await Pay(partial.MembershipId, 4000m, new DateOnly(2026, 8, 30));

        var stats = await Billing(r => r.GetStats(Ct));

        // Facturado en septiembre: 42.000 + 10.000 + 10.000. Cobrado con fecha de septiembre: 42.000 (los 4.000 son de agosto)
        Assert.Equal(("2026-09", true, 62000m, 42000m), (stats.Month, stats.IsGenerated, stats.Billed, stats.Collected));
        Assert.Equal(16000m, stats.PendingThisMonth);
        // Vencido (septiembre venció el 10): agosto y septiembre de la deudora y lo que falta de la parcial
        Assert.Equal(26000m, stats.OverdueAmount);
        Assert.Equal((1, 2), (stats.MembershipsUpToDate, stats.MembershipsWithDebt));
    }

    [Fact]
    public async Task GetStats_Empty()
    {
        var stats = await Billing(r => r.GetStats(Ct));

        Assert.Equal(("2026-09", false, 0m, 0m, 0m, 0m, 0, 0),
            (stats.Month, stats.IsGenerated, stats.Billed, stats.Collected, stats.PendingThisMonth, stats.OverdueAmount,
             stats.MembershipsUpToDate, stats.MembershipsWithDebt));
    }

    [Fact]
    public async Task Instants_AreReadAsUtc()
    {
        var charge = await WithCharges(NewCharge(), September);
        await Pay(charge.MembershipId, 100m);

        Assert.Equal(DateTimeKind.Utc, (await Account(charge.MembershipId)).Payments.Single().RegisteredAt.Kind);
    }
}
