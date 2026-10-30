using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Billing.Application.Jobs;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.API.Tests;

/// <summary>
/// Cuotas y pagos de punta a punta: el proceso mensual genera las cuotas con el detalle de Members, el Admin registra
/// pagos y el titular ve su estado de cuenta. El reloj está en el 27/09/2026: la cuota de septiembre ya venció (el 10).
/// </summary>
public class BillingEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    private async Task<int> GenerateCharges()
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MonthlyChargesJob>().RunAsync(Ct);
    }

    private static async Task<AccountDto> MyAccount(Session session) =>
        await Read<AccountDto>(await session.Client.GetAsync("/api/Billing/me", Ct));

    private static async Task<HttpResponseMessage> Pay(Session admin, Guid membershipId, decimal amount) =>
        await admin.Client.PostAsJsonAsync(
            $"/api/Billing/memberships/{membershipId}/payments", new RegisterPaymentRequest(amount, PaymentMethod.Transfer, null, "Transferencia"), Json, Ct);

    /// <summary>Juana, titular de un plan individual de 10.000, inscripta en Hockey (1.500).</summary>
    private async Task<(Session Admin, Session Holder, MembershipDto Membership)> ClubWithAMember()
    {
        var admin = await SignInAdmin();
        var holder = await SignIn("juana@parquesur.test");
        var plan = await CreatePlan(admin.Client, "Individual", PlanKind.Individual, 10000);
        var (_, category) = await CreateSport(admin.Client, "Hockey", 1500);
        var membership = await ActiveMembership(admin.Client, holder, plan.Id);
        membership = await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/{membership.Members[0].Id}/enrollments", new EnrollRequest(category.Id), Json, Ct));
        return (admin, holder, membership);
    }

    [Fact]
    public async Task MonthlyJob_GeneratesTheChargeWithTheDetailOfTheMembership_Once()
    {
        var (_, holder, membership) = await ClubWithAMember();

        Assert.Equal(1, await GenerateCharges());
        Assert.Equal(0, await GenerateCharges());

        var account = await MyAccount(holder);
        Assert.Equal((membership.Id, holder.UserId, "Juana Pérez", 11500m, 11500m),
            (account.MembershipId, account.HolderUserId, account.HolderName, account.Balance, account.OverdueAmount));
        var charge = Assert.Single(account.Charges);
        Assert.Equal(("2026-09", new DateOnly(2026, 9, 10), 11500m, ChargeStatus.Pending, true),
            (charge.Month, charge.DueDate, charge.Total, charge.Status, charge.IsOverdue));
        Assert.Equal(
            [
                new ChargeLineDto(ChargeLineKind.Plan, "Cuota social · Individual", 10000m),
                new ChargeLineDto(ChargeLineKind.Sport, "Hockey · Juana Pérez", 1500m),
            ],
            charge.Lines);
        // La misma cuota que muestra la afiliación
        Assert.Equal(membership.MonthlyTotal, charge.Total);
    }

    [Fact]
    public async Task RegisterPayment_UpdatesTheAccount_AndNotifiesTheHolder()
    {
        var (admin, holder, membership) = await ClubWithAMember();
        await GenerateCharges();

        var account = await Read<AccountDto>(await Pay(admin, membership.Id, 4000m));

        Assert.Equal((7500m, ChargeStatus.PartiallyPaid), (account.Balance, account.Charges.Single().Status));
        var payment = Assert.Single(account.Payments);
        Assert.Equal((4000m, PaymentMethod.Transfer, "Transferencia", Today), (payment.Amount, payment.Method, payment.Note, payment.PaidOn));
        Assert.Equal([("2026-09", 4000m)], payment.Allocations.Select(a => (a.Month, a.Amount)));

        var notifications = await Read<PagedResult<NotificationDto>>(await holder.Client.GetAsync("/api/Notifications", Ct));
        var notification = Assert.Single(notifications.Items, n => n.Type == NotificationType.PaymentRegistered);
        Assert.Equal(("Registramos tu pago de $ 4.000", "Se aplicó a: septiembre $ 4.000. Saldo pendiente: $ 7.500."),
            (notification.Title, notification.Body));
        await Fixture.Emails.WaitFor(m => m.To == holder.Email && m.Subject.Contains("Registramos tu pago"));
    }

    [Fact]
    public async Task RegisterPayment_MoreThanOwed_BadRequest()
    {
        var (admin, _, membership) = await ClubWithAMember();
        await GenerateCharges();

        await Problem(await Pay(admin, membership.Id, 11500.01m), HttpStatusCode.BadRequest, "PaymentExceedsBalance");
    }

    [Fact]
    public async Task VoidPayment_TheMonthIsOwedAgain()
    {
        var (admin, holder, membership) = await ClubWithAMember();
        await GenerateCharges();
        var paymentId = (await Read<AccountDto>(await Pay(admin, membership.Id, 11500m))).Payments.Single().Id;
        Assert.Equal(0m, (await MyAccount(holder)).Balance);

        var account = await Read<AccountDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Billing/payments/{paymentId}/void", new VoidRequest("Transferencia rechazada"), Json, Ct));

        Assert.Equal((11500m, PaymentStatus.Voided), (account.Balance, account.Payments.Single().Status));

        var notifications = await Read<PagedResult<NotificationDto>>(await holder.Client.GetAsync("/api/Notifications", Ct));
        var notification = Assert.Single(notifications.Items, n => n.Type == NotificationType.PaymentVoided);
        Assert.Equal(("Anulamos tu pago de $ 11.500", "Motivo: Transferencia rechazada. Saldo pendiente: $ 11.500."),
            (notification.Title, notification.Body));
        await Fixture.Emails.WaitFor(m => m.To == holder.Email && m.Subject.Contains("Anulamos tu pago"));
    }

    [Fact]
    public async Task CreateCharge_ByHand_ThenTwiceConflict_FutureBadRequest()
    {
        var (admin, _, membership) = await ClubWithAMember();
        var url = $"/api/Billing/memberships/{membership.Id}/charges";

        var account = await Read<AccountDto>(await admin.Client.PostAsJsonAsync(url, new CreateChargeRequest("2026-08"), Json, Ct));

        Assert.Equal("2026-08", account.Charges.Single().Month);
        await Problem(await admin.Client.PostAsJsonAsync(url, new CreateChargeRequest("2026-08"), Json, Ct), HttpStatusCode.Conflict, "ChargeAlreadyExists");
        await Problem(await admin.Client.PostAsJsonAsync(url, new CreateChargeRequest("2026-10"), Json, Ct), HttpStatusCode.BadRequest, "ChargeMonthInFuture");
        await Problem(await admin.Client.PostAsJsonAsync($"/api/Billing/memberships/{Guid.NewGuid()}/charges", new CreateChargeRequest("2026-08"), Json, Ct),
            HttpStatusCode.NotFound, "MembershipNotFound");
    }

    [Fact]
    public async Task VoidCharge_WithReason()
    {
        var (admin, holder, _) = await ClubWithAMember();
        await GenerateCharges();
        var chargeId = (await MyAccount(holder)).Charges.Single().Id;

        var account = await Read<AccountDto>(await admin.Client.PostAsJsonAsync($"/api/Billing/charges/{chargeId}/void", new VoidRequest("Bonificado"), Json, Ct));

        Assert.Equal((0m, ChargeStatus.Voided, "Bonificado"), (account.Balance, account.Charges.Single().Status, account.Charges.Single().VoidReason));
        await Problem(await admin.Client.PostAsJsonAsync($"/api/Billing/charges/{chargeId}/void", new VoidRequest("Otra vez"), Json, Ct),
            HttpStatusCode.BadRequest, "ChargeVoided");
    }

    [Fact]
    public async Task Debtors_AndStats()
    {
        var (admin, _, membership) = await ClubWithAMember();
        await GenerateCharges();

        var debtors = await Read<PagedResult<DebtorDto>>(await admin.Client.GetAsync("/api/Billing/debtors?search=juana", Ct));
        var debtor = Assert.Single(debtors.Items);
        Assert.Equal((membership.Id, "Juana Pérez", "juana@parquesur.test", 1, 11500m), (debtor.MembershipId, debtor.HolderName, debtor.HolderEmail, debtor.OverdueCount, debtor.OverdueAmount));
        // Lo que hace falta para el recordatorio por WhatsApp
        Assert.Equal(("Juana", "+5491123456789"), (debtor.HolderFirstName, debtor.HolderPhoneNumber));
        Assert.Equal([new PendingChargeDto("2026-09", new DateOnly(2026, 9, 10), 11500m, true)], debtor.PendingCharges);
        Assert.Empty((await Read<PagedResult<DebtorDto>>(await admin.Client.GetAsync("/api/Billing/debtors?minOverdue=2", Ct))).Items);

        await Pay(admin, membership.Id, 11500m);

        Assert.Empty((await Read<PagedResult<DebtorDto>>(await admin.Client.GetAsync("/api/Billing/debtors", Ct))).Items);
        var stats = await Read<BillingStatsDto>(await admin.Client.GetAsync("/api/Billing/stats", Ct));
        Assert.Equal(("2026-09", true, 11500m, 11500m, 0m, 1, 0),
            (stats.Month, stats.IsGenerated, stats.Billed, stats.Collected, stats.OverdueAmount, stats.MembershipsUpToDate, stats.MembershipsWithDebt));
    }

    [Fact]
    public async Task MyAccount_NotTheHolder_Forbidden_WithoutMembership_NotFound()
    {
        var admin = await SignInAdmin();
        var holder = await SignIn("marta@parquesur.test", "Marta");
        var membership = await ActiveMembership(admin.Client, holder, (await CreatePlan(admin.Client)).Id);
        var son = await SignIn("pedro@parquesur.test", "Pedro", gender: Shared.Enums.Gender.Male);
        await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/account", new AddMemberWithAccountRequest(son.Email), Json, Ct));
        var stranger = await SignIn("nadie@parquesur.test", "Nadie");

        await Problem(await son.Client.GetAsync("/api/Billing/me", Ct), HttpStatusCode.Forbidden, "BillingNotHolder");
        await Problem(await stranger.Client.GetAsync("/api/Billing/me", Ct), HttpStatusCode.NotFound, "BillingNoMembership");
        Assert.Empty((await MyAccount(holder)).Charges);
    }
}
