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
using ParqueSur.Users.Contracts.Dtos;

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

    private async Task<int> SendDuesReminders()
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<DuesRemindersJob>().RunAsync(Ct);
    }

    private static async Task<HttpResponseMessage> SetWhatsAppConsent(Session session, bool consent) =>
        await session.Client.PutAsJsonAsync("/api/Users/me/whatsapp-consent", new WhatsAppConsentRequest(consent), Json, Ct);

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

    // --- Aviso de la cuota del mes ------------------------------------------------------------------

    /// <summary>El 2 de octubre: la cuota de octubre recién generada, que vence el 10.</summary>
    private void StartOfOctober() => Fixture.Clock.SetUtcNow(new DateTime(2026, 10, 2, 15, 0, 0, DateTimeKind.Utc));

    [Fact]
    public async Task DuesReminder_WithConsent_GoesByWhatsApp_InTheAppToo_Once()
    {
        StartOfOctober();
        var (_, holder, _) = await ClubWithAMember();
        await GenerateCharges();
        var user = await Read<UserDto>(await SetWhatsAppConsent(holder, true));
        Assert.NotNull(user.WhatsAppConsentAt);

        Assert.Equal(1, await SendDuesReminders());

        var message = await Fixture.WhatsApp.WaitFor(m => m.To == "+5491123456789");
        Assert.Contains("Hola, Juana.", message.Text);
        Assert.Contains("*Cuota de octubre: $ 11.500*", message.Text);
        Assert.Contains("Vence el 10/10.", message.Text);
        // El email es el respaldo: no hace falta
        await Fixture.Emails.AssertNone(m => m.Subject.Contains("Cuota de octubre"));
        var notifications = await Read<PagedResult<NotificationDto>>(await holder.Client.GetAsync("/api/Notifications", Ct));
        Assert.Equal("Cuota de octubre: $ 11.500", Assert.Single(notifications.Items, n => n.Type == NotificationType.DuesReminder).Title);

        // Una sola vez por cuota
        Assert.Equal(0, await SendDuesReminders());
    }

    [Fact]
    public async Task DuesReminder_WithoutConsent_GoesByEmail_AndTheDebtorSaysSo()
    {
        StartOfOctober();
        var (admin, holder, membership) = await ClubWithAMember();
        // Debe septiembre (vencida el 10/09)
        await Read<AccountDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Billing/memberships/{membership.Id}/charges", new CreateChargeRequest("2026-09"), Json, Ct));
        await GenerateCharges();
        await Read<UserDto>(await SetWhatsAppConsent(holder, true));
        Assert.Null((await Read<UserDto>(await SetWhatsAppConsent(holder, false))).WhatsAppConsentAt);

        Assert.Equal(1, await SendDuesReminders());

        var email = await Fixture.Emails.WaitFor(m => m.To == holder.Email && m.Subject == "Cuota de octubre: $ 11.500");
        Assert.Contains("Además tienes pendiente: septiembre $ 11.500. Total a pagar: $ 23.000.", email.TextBody);
        await Fixture.WhatsApp.AssertNone(_ => true);

        // El Admin ve que no se le puede avisar por WhatsApp
        var debtor = Assert.Single((await Read<PagedResult<DebtorDto>>(await admin.Client.GetAsync("/api/Billing/debtors", Ct))).Items);
        Assert.False(debtor.HolderWhatsAppConsent);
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

    // --- Bonificaciones ------------------------------------------------------------------------------

    /// <summary>
    /// El ejemplo del club: la secretaria pasa al plan bonificado "Secretaría" ($30.000, informativo) y hace Hockey
    /// ($5.000): su cuota es de $5.000, con la cuota social en $0. La Secretaría puede hacerlo.
    /// </summary>
    [Fact]
    public async Task MonthlyJob_BonifiedPlan_ChargesOnlyTheSport()
    {
        var admin = await SignInAdmin();
        var office = await SignInSecretary();
        var holder = await SignIn("juana@parquesur.test");
        var individual = await CreatePlan(admin.Client, "Individual", PlanKind.Individual, 10000);
        var staffPlan = await Read<PlanDto>(await office.Client.PostAsJsonAsync(
            "/api/Plans", new CreatePlanRequest("Secretaría", PlanKind.Individual, null, IsPublic: false, IsBonified: true), Json, Ct),
            HttpStatusCode.Created);
        await Read<PlanFeeDto>(await office.Client.PostAsJsonAsync(
            $"/api/Plans/{staffPlan.Id}/fees", new AddPlanFeeRequest(30000, Today), Json, Ct), HttpStatusCode.Created);
        var (_, category) = await CreateSport(admin.Client, "Hockey", 5000);
        var membership = await ActiveMembership(admin.Client, holder, individual.Id);
        await Read<MembershipDto>(await office.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/{membership.Members[0].Id}/enrollments", new EnrollRequest(category.Id), Json, Ct));

        var changed = await Read<MembershipDto>(await office.Client.PutAsJsonAsync(
            $"/api/Memberships/{membership.Id}/plan", new ChangePlanRequest(staffPlan.Id), Json, Ct));

        Assert.Equal(("Secretaría", true, 30000m, 5000m), (changed.Plan.Name, changed.Plan.IsBonified, changed.CurrentFee!.Amount, changed.MonthlyTotal));
        // No se ofrece en la autogestión
        var publicPlans = await Read<List<PlanDto>>(await holder.Client.GetAsync("/api/Plans", Ct));
        Assert.DoesNotContain(publicPlans, p => p.Id == staffPlan.Id);
        // El titular se entera del cambio
        var notifications = await Read<PagedResult<NotificationDto>>(await holder.Client.GetAsync("/api/Notifications", Ct));
        Assert.Contains(notifications.Items, n => n.Type == NotificationType.MembershipPlanChanged);

        Assert.Equal(1, await GenerateCharges());

        var charge = Assert.Single((await MyAccount(holder)).Charges);
        Assert.Equal((5000m, ChargeStatus.Pending), (charge.Total, charge.Status));
        Assert.Equal(
            [
                new ChargeLineDto(ChargeLineKind.Plan, "Cuota social · Secretaría (bonificada)", 0m),
                new ChargeLineDto(ChargeLineKind.Sport, "Hockey · Juana Pérez", 5000m),
            ],
            charge.Lines);
    }

    /// <summary>
    /// Una inscripción bonificada deja solo la cuota social. La cuota ya emitida no cambia: se anula y se vuelve a
    /// generar, y la nueva sale con la bonificación.
    /// </summary>
    [Fact]
    public async Task BonifiedEnrollment_ChargesOnlyTheSocialFee_AfterVoidingAndRegenerating()
    {
        var (admin, holder, membership) = await ClubWithAMember();
        await GenerateCharges();
        var issued = Assert.Single((await MyAccount(holder)).Charges);
        var enrollmentId = membership.Members[0].Enrollments.Single().Id;

        var bonified = await Read<MembershipDto>(await admin.Client.PostAsync(
            $"/api/Memberships/{membership.Id}/enrollments/{enrollmentId}/bonify", null, Ct));

        Assert.True(bonified.Members[0].Enrollments.Single().IsBonified);
        Assert.Equal(10000m, bonified.MonthlyTotal);
        Assert.Equal(11500m, Assert.Single((await MyAccount(holder)).Charges).Total);

        await Read<AccountDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Billing/charges/{issued.Id}/void", new VoidRequest("Se bonificó Hockey"), Json, Ct));
        var account = await Read<AccountDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Billing/memberships/{membership.Id}/charges", new CreateChargeRequest("2026-09"), Json, Ct));

        var regenerated = Assert.Single(account.Charges, c => c.Status != ChargeStatus.Voided);
        Assert.Equal(10000m, regenerated.Total);
        Assert.Equal(
            [
                new ChargeLineDto(ChargeLineKind.Plan, "Cuota social · Individual", 10000m),
                new ChargeLineDto(ChargeLineKind.Sport, "Hockey · Juana Pérez (bonificado)", 0m),
            ],
            regenerated.Lines);
        var notification = Assert.Single(
            (await Read<PagedResult<NotificationDto>>(await holder.Client.GetAsync("/api/Notifications", Ct))).Items,
            n => n.Type == NotificationType.EnrollmentBonified);
        Assert.Equal("Bonificamos el arancel de Hockey", notification.Title);

        var unbonified = await Read<MembershipDto>(await admin.Client.PostAsync(
            $"/api/Memberships/{membership.Id}/enrollments/{enrollmentId}/unbonify", null, Ct));
        Assert.Equal(11500m, unbonified.MonthlyTotal);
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
