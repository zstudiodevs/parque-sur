using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Billing.Application.Notifications;
using ParqueSur.Billing.Application.Services;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Billing.Contracts.Services;
using ParqueSur.Billing.Domain.Exceptions;
using ParqueSur.Billing.Persistence.Exceptions;
using ParqueSur.Members.Contracts.Billing;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Billing.Application.Tests;

public class BillingServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly TestClock clock = new();
    private readonly IBillingRepository billing = Substitute.For<IBillingRepository>();
    private readonly IMembershipFees fees = Substitute.For<IMembershipFees>();
    private readonly IUserDirectory users = Substitute.For<IUserDirectory>();
    private readonly INotificationPublisher notifications = Substitute.For<INotificationPublisher>();
    private readonly IBillingService service;

    private readonly Guid adminId = Guid.NewGuid();
    private readonly UserSummaryDto marta = new(Guid.NewGuid(), "Marta", "Gómez", "marta@parquesur.test", new DateOnly(1980, 3, 1), Gender.Female, "+5491123456789");
    private readonly MembershipFeesDto family;

    public BillingServiceTests()
    {
        family = new MembershipFeesDto(Guid.NewGuid(), MembershipStatus.Active, marta.Id, "Marta Gómez",
        [
            new FeeLineDto(FeeLineKind.Plan, "Cuota social · Grupo familiar", 30000m),
            new FeeLineDto(FeeLineKind.Sport, "Hockey · Lucía Gómez", 12000m),
        ], 42000m);
        service = new BillingService(
            NullLogger<BillingService>.Instance, billing, fees, users,
            new BillingNotifier(NullLogger<BillingNotifier>.Instance, notifications, clock.Club), clock.Club);

        fees.Get(family.MembershipId, Arg.Any<CancellationToken>()).Returns(family);
        billing.GetAccount(family.MembershipId, Arg.Any<CancellationToken>()).Returns(EmptyAccount(family.MembershipId));
        users.GetByIds(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<UserSummaryDto>)[.. new[] { marta }.Where(u => call.Arg<IEnumerable<Guid>>().Contains(u.Id))]);
    }

    private static AccountDataDto EmptyAccount(Guid membershipId) => new(membershipId, 0, 0, [], []);

    private IReadOnlyList<NewNotification> Published() =>
        [.. notifications.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(INotificationPublisher.PublishAsync))
            .SelectMany(c => (IReadOnlyCollection<NewNotification>)c.GetArguments()[0]!)];

    private static T Success<T>(OperationResult<T> result)
    {
        Assert.True(result.IsSuccess, $"{result.ErrorCode}: {result.ErrorMessage}");
        return result.Value!;
    }

    private static void Failure<T>(OperationResult<T> result, OperationErrorType type, string code)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal((type, code), (result.ErrorType, result.ErrorCode));
    }

    // --- Estado de cuenta ------------------------------------------------------------------------------

    [Fact]
    public async Task GetMyAccount_Holder_GetsTheAccountWithTheHolderName()
    {
        fees.GetMembershipOfUser(marta.Id, Ct).Returns(new UserMembershipDto(family.MembershipId, MembershipStatus.Active, IsHolder: true));
        billing.GetAccount(family.MembershipId, Ct).Returns(new AccountDataDto(family.MembershipId, 42000m, 0m, [], []));

        var account = Success(await service.GetMyAccountAsync(marta.Id, Ct));

        Assert.Equal((family.MembershipId, marta.Id, "Marta Gómez", 42000m, 0m),
            (account.MembershipId, account.HolderUserId, account.HolderName, account.Balance, account.OverdueAmount));
    }

    [Fact]
    public async Task GetMyAccount_NotHolder_Forbidden()
    {
        var son = Guid.NewGuid();
        fees.GetMembershipOfUser(son, Ct).Returns(new UserMembershipDto(family.MembershipId, MembershipStatus.Active, IsHolder: false));

        Failure(await service.GetMyAccountAsync(son, Ct), OperationErrorType.Forbidden, "BillingNotHolder");
        await billing.DidNotReceiveWithAnyArgs().GetAccount(default, default);
    }

    [Fact]
    public async Task GetMyAccount_NeverHadAMembership_NotFound()
    {
        fees.GetMembershipOfUser(marta.Id, Ct).Returns((UserMembershipDto?)null);

        Failure(await service.GetMyAccountAsync(marta.Id, Ct), OperationErrorType.NotFound, "BillingNoMembership");
    }

    [Fact]
    public async Task GetAccount_UnknownMembership_PropagatesTheNotFoundOfMembers()
    {
        var id = Guid.NewGuid();
        fees.Get(id, Ct).ThrowsAsync(new FakeNotFoundException());

        Failure(await service.GetAccountAsync(id, Ct), OperationErrorType.NotFound, "FakeNotFound");
    }

    [Fact]
    public async Task GetAccount_UnexpectedException_Propagates()
    {
        billing.GetAccount(family.MembershipId, Ct).ThrowsAsync(new InvalidOperationException("BD caída"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetAccountAsync(family.MembershipId, Ct));
    }

    // --- Cuotas a mano ---------------------------------------------------------------------------------

    [Fact]
    public async Task CreateCharge_UsesTheCurrentFeesOfTheMembership()
    {
        Success(await service.CreateChargeAsync(adminId, family.MembershipId, new CreateChargeRequest("2026-08"), Ct));

        await billing.Received(1).CreateCharge(
            new DateOnly(2026, 8, 1),
            Arg.Is<NewChargeDto>(c => c.MembershipId == family.MembershipId && c.HolderUserId == marta.Id
                && c.Lines.SequenceEqual(new[]
                {
                    new ChargeLineDto(ChargeLineKind.Plan, "Cuota social · Grupo familiar", 30000m),
                    new ChargeLineDto(ChargeLineKind.Sport, "Hockey · Lucía Gómez", 12000m),
                })),
            adminId,
            Ct);
    }

    [Fact]
    public async Task CreateCharge_TheCurrentMonth_IsAllowed()
    {
        Success(await service.CreateChargeAsync(adminId, family.MembershipId, new CreateChargeRequest("2026-09"), Ct));

        await billing.Received(1).CreateCharge(new DateOnly(2026, 9, 1), Arg.Any<NewChargeDto>(), adminId, Ct);
    }

    [Theory]
    [InlineData("2026-9")]
    [InlineData("09/2026")]
    [InlineData("")]
    public async Task CreateCharge_BadMonth_Validation(string month)
    {
        Failure(await service.CreateChargeAsync(adminId, family.MembershipId, new CreateChargeRequest(month), Ct),
            OperationErrorType.Validation, "BillingMonthFormat");
        await billing.DidNotReceiveWithAnyArgs().CreateCharge(default, default!, default, default);
    }

    [Fact]
    public async Task CreateCharge_FutureMonth_Validation() =>
        Failure(await service.CreateChargeAsync(adminId, family.MembershipId, new CreateChargeRequest("2026-10"), Ct),
            OperationErrorType.Validation, "ChargeMonthInFuture");

    [Theory]
    [InlineData(MembershipStatus.Pending)]
    [InlineData(MembershipStatus.Cancelled)]
    [InlineData(MembershipStatus.Rejected)]
    public async Task CreateCharge_MembershipNotActiveOrSuspended_Validation(MembershipStatus status)
    {
        fees.Get(family.MembershipId, Ct).Returns(family with { Status = status });

        Failure(await service.CreateChargeAsync(adminId, family.MembershipId, new CreateChargeRequest("2026-09"), Ct),
            OperationErrorType.Validation, "MembershipNotBillable");
        await billing.DidNotReceiveWithAnyArgs().CreateCharge(default, default!, default, default);
    }

    [Fact]
    public async Task CreateCharge_Suspended_IsAllowed()
    {
        fees.Get(family.MembershipId, Ct).Returns(family with { Status = MembershipStatus.Suspended });

        Success(await service.CreateChargeAsync(adminId, family.MembershipId, new CreateChargeRequest("2026-09"), Ct));
    }

    [Fact]
    public async Task CreateCharge_AlreadyExists_Conflict()
    {
        billing.CreateCharge(default, default!, default, default).ThrowsAsyncForAnyArgs(new ChargeAlreadyExistsException(new DateOnly(2026, 9, 1)));

        Failure(await service.CreateChargeAsync(adminId, family.MembershipId, new CreateChargeRequest("2026-09"), Ct),
            OperationErrorType.Conflict, "ChargeAlreadyExists");
    }

    [Fact]
    public async Task VoidCharge_ReturnsTheAccountOfItsMembership()
    {
        var chargeId = Guid.NewGuid();
        billing.VoidCharge(chargeId, "Error", adminId, Ct).Returns(family.MembershipId);

        Assert.Equal(family.MembershipId, Success(await service.VoidChargeAsync(adminId, chargeId, new VoidRequest("Error"), Ct)).MembershipId);
    }

    [Fact]
    public async Task VoidCharge_WithPayments_Validation()
    {
        billing.VoidCharge(default, default!, default, default).ThrowsAsyncForAnyArgs(new ChargeHasPaymentsException(Guid.NewGuid()));

        Failure(await service.VoidChargeAsync(adminId, Guid.NewGuid(), new VoidRequest("Error"), Ct), OperationErrorType.Validation, "ChargeHasPayments");
    }

    // --- Pagos -----------------------------------------------------------------------------------------

    private PaymentDto Payment(Guid id, decimal amount, params PaymentAllocationDto[] allocations) =>
        new(id, amount, clock.Today, PaymentMethod.Transfer, null, PaymentStatus.Active, null, clock.UtcNow, allocations);

    [Fact]
    public async Task RegisterPayment_NotifiesTheHolderWithTheMonthsAndTheBalance()
    {
        var paymentId = Guid.NewGuid();
        var request = new RegisterPaymentRequest(54000m, PaymentMethod.Transfer, null, null);
        billing.RegisterPayment(family.MembershipId, request, adminId, Ct).Returns(paymentId);
        billing.GetAccount(family.MembershipId, Ct).Returns(new AccountDataDto(family.MembershipId, 30000m, 0m, [],
        [
            Payment(Guid.NewGuid(), 1000m),
            Payment(paymentId, 54000m, new PaymentAllocationDto(Guid.NewGuid(), "2026-08", 42000m), new PaymentAllocationDto(Guid.NewGuid(), "2026-09", 12000m)),
        ]));

        var account = Success(await service.RegisterPaymentAsync(adminId, family.MembershipId, request, Ct));

        Assert.Equal(30000m, account.Balance);
        var notification = Assert.Single(Published());
        Assert.Equal((marta.Id, NotificationType.PaymentRegistered, "/membership", true),
            (notification.UserId, notification.Type, notification.Link, notification.SendEmail));
        Assert.Equal("Registramos tu pago de $ 54.000", notification.Title);
        Assert.Equal("Se aplicó a: agosto $ 42.000, septiembre $ 12.000. Saldo pendiente: $ 30.000.", notification.Body);
    }

    [Fact]
    public async Task RegisterPayment_UpToDate_SaysSo()
    {
        var paymentId = Guid.NewGuid();
        billing.RegisterPayment(default, default!, default, default).ReturnsForAnyArgs(paymentId);
        billing.GetAccount(family.MembershipId, Ct).Returns(new AccountDataDto(family.MembershipId, 0m, 0m, [],
            [Payment(paymentId, 42000.5m, new PaymentAllocationDto(Guid.NewGuid(), "2025-12", 42000.5m))]));

        Success(await service.RegisterPaymentAsync(adminId, family.MembershipId, new RegisterPaymentRequest(42000.5m, PaymentMethod.Cash, null, null), Ct));

        var notification = Assert.Single(Published());
        Assert.Equal("Registramos tu pago de $ 42.000,50", notification.Title);
        Assert.Equal("Se aplicó a: diciembre 2025 $ 42.000,50. Estás al día.", notification.Body);
    }

    [Fact]
    public async Task RegisterPayment_TheHolderIsTheAdmin_NoNotification()
    {
        var paymentId = Guid.NewGuid();
        billing.RegisterPayment(default, default!, default, default).ReturnsForAnyArgs(paymentId);
        billing.GetAccount(family.MembershipId, Ct).Returns(new AccountDataDto(family.MembershipId, 0m, 0m, [], [Payment(paymentId, 100m)]));

        Success(await service.RegisterPaymentAsync(marta.Id, family.MembershipId, new RegisterPaymentRequest(100m, PaymentMethod.Cash, null, null), Ct));

        Assert.Empty(Published());
    }

    [Fact]
    public async Task RegisterPayment_NotificationFails_TheOperationSucceeds()
    {
        var paymentId = Guid.NewGuid();
        billing.RegisterPayment(default, default!, default, default).ReturnsForAnyArgs(paymentId);
        billing.GetAccount(family.MembershipId, Ct).Returns(new AccountDataDto(family.MembershipId, 0m, 0m, [], [Payment(paymentId, 100m)]));
        notifications.PublishAsync(default!, default).ThrowsAsyncForAnyArgs(new InvalidOperationException("caído"));

        Success(await service.RegisterPaymentAsync(adminId, family.MembershipId, new RegisterPaymentRequest(100m, PaymentMethod.Cash, null, null), Ct));
    }

    [Fact]
    public async Task RegisterPayment_ExceedsTheBalance_Validation()
    {
        billing.RegisterPayment(default, default!, default, default).ThrowsAsyncForAnyArgs(new PaymentExceedsBalanceException(100m, 50m));

        Failure(await service.RegisterPaymentAsync(adminId, family.MembershipId, new RegisterPaymentRequest(100m, PaymentMethod.Cash, null, null), Ct),
            OperationErrorType.Validation, "PaymentExceedsBalance");
        Assert.Empty(Published());
    }

    [Fact]
    public async Task RegisterPayment_UnknownMembership_DoesNotRegister()
    {
        var id = Guid.NewGuid();
        fees.Get(id, Ct).ThrowsAsync(new FakeNotFoundException());

        Failure(await service.RegisterPaymentAsync(adminId, id, new RegisterPaymentRequest(100m, PaymentMethod.Cash, null, null), Ct),
            OperationErrorType.NotFound, "FakeNotFound");
        await billing.DidNotReceiveWithAnyArgs().RegisterPayment(default, default!, default, default);
    }

    private PaymentDto VoidedPayment(Guid id, decimal amount, string? reason) =>
        Payment(id, amount) with { Status = PaymentStatus.Voided, VoidReason = reason };

    [Fact]
    public async Task VoidPayment_NotifiesTheHolderWithTheReasonAndTheBalance()
    {
        var paymentId = Guid.NewGuid();
        billing.VoidPayment(paymentId, "Transferencia rechazada", adminId, Ct).Returns(family.MembershipId);
        billing.GetAccount(family.MembershipId, Ct).Returns(new AccountDataDto(family.MembershipId, 54000m, 42000m, [],
            [VoidedPayment(paymentId, 54000m, "Transferencia rechazada")]));

        Success(await service.VoidPaymentAsync(adminId, paymentId, new VoidRequest("Transferencia rechazada"), Ct));

        var notification = Assert.Single(Published());
        Assert.Equal((marta.Id, NotificationType.PaymentVoided, "/membership", true),
            (notification.UserId, notification.Type, notification.Link, notification.SendEmail));
        Assert.Equal("Anulamos tu pago de $ 54.000", notification.Title);
        Assert.Equal("Motivo: Transferencia rechazada. Saldo pendiente: $ 54.000.", notification.Body);
    }

    [Fact]
    public async Task VoidPayment_TheHolderIsTheAdmin_NoNotification()
    {
        var paymentId = Guid.NewGuid();
        billing.VoidPayment(default, default!, default, default).ReturnsForAnyArgs(family.MembershipId);
        billing.GetAccount(family.MembershipId, Ct).Returns(new AccountDataDto(family.MembershipId, 100m, 0m, [], [VoidedPayment(paymentId, 100m, "x")]));

        Success(await service.VoidPaymentAsync(marta.Id, paymentId, new VoidRequest("x"), Ct));

        Assert.Empty(Published());
    }

    [Fact]
    public async Task VoidPayment_ReturnsTheAccount()
    {
        var paymentId = Guid.NewGuid();
        billing.VoidPayment(paymentId, "Rechazada", adminId, Ct).Returns(family.MembershipId);
        billing.GetAccount(family.MembershipId, Ct).Returns(new AccountDataDto(family.MembershipId, 100m, 0m, [], [VoidedPayment(paymentId, 100m, "Rechazada")]));

        Assert.Equal(family.MembershipId, Success(await service.VoidPaymentAsync(adminId, paymentId, new VoidRequest("Rechazada"), Ct)).MembershipId);
    }

    [Fact]
    public async Task VoidPayment_Unknown_NotFound()
    {
        billing.VoidPayment(default, default!, default, default).ThrowsAsyncForAnyArgs(new PaymentNotFoundException(Guid.NewGuid()));

        Failure(await service.VoidPaymentAsync(adminId, Guid.NewGuid(), new VoidRequest("x"), Ct), OperationErrorType.NotFound, "PaymentNotFound");
    }

    // --- Deudores y resumen ----------------------------------------------------------------------------

    [Fact]
    public async Task SearchDebtors_CompletesTheHolderFromUsers()
    {
        var unknownHolder = Guid.NewGuid();
        PendingChargeDto[] pending = [new("2026-07", new DateOnly(2026, 7, 10), 30000m, true)];
        billing.SearchDebtors(2, null, 1, 20, Ct).Returns(new PagedResult<DebtorDataDto>(
        [
            new DebtorDataDto(family.MembershipId, marta.Id, 3, 90000m, new DateOnly(2026, 7, 10), pending),
            new DebtorDataDto(Guid.NewGuid(), unknownHolder, 2, 20000m, new DateOnly(2026, 8, 10), []),
        ], 2, 1, 20));

        var page = Success(await service.SearchDebtorsAsync(null, 2, 1, 20, Ct));

        Assert.Equal(2, page.Total);
        Assert.Equal(("Marta Gómez", "Marta", "marta@parquesur.test", "+5491123456789", 3, 90000m),
            (page.Items[0].HolderName, page.Items[0].HolderFirstName, page.Items[0].HolderEmail, page.Items[0].HolderPhoneNumber, page.Items[0].OverdueCount, page.Items[0].OverdueAmount));
        Assert.Same(pending, page.Items[0].PendingCharges);
        Assert.Equal((string.Empty, string.Empty, null), (page.Items[1].HolderName, page.Items[1].HolderEmail, page.Items[1].HolderPhoneNumber));
        await users.DidNotReceiveWithAnyArgs().SearchIds(default!, default, default);
    }

    [Fact]
    public async Task SearchDebtors_WithSearch_FiltersByTheMatchingUsers_AndClampsThePage()
    {
        users.SearchIds("gómez", Arg.Any<int>(), Ct).Returns([marta.Id]);
        billing.SearchDebtors(default, default, default, default, default).ReturnsForAnyArgs(new PagedResult<DebtorDataDto>([], 0, 1, 100));

        Success(await service.SearchDebtorsAsync(" gómez ", 1, 0, 1000, Ct));

        await billing.Received(1).SearchDebtors(1, Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Single() == marta.Id), 1, BillingService.MaxPageSize, Ct);
    }

    [Fact]
    public async Task ExportDebtors_AsksForEveryDebtorUpToTheLimit()
    {
        users.SearchIds("gómez", Arg.Any<int>(), Ct).Returns([marta.Id]);
        billing.SearchDebtors(default, default, default, default, default).ReturnsForAnyArgs(new PagedResult<DebtorDataDto>(
            [new DebtorDataDto(family.MembershipId, marta.Id, 3, 90000m, new DateOnly(2026, 7, 10), [])], 1, 1, BillingService.MaxExportRows));

        var debtors = Success(await service.ExportDebtorsAsync("gómez", 2, Ct));

        Assert.Equal("Marta Gómez", Assert.Single(debtors).HolderName);
        await billing.Received(1).SearchDebtors(2, Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Single() == marta.Id), 1, BillingService.MaxExportRows, Ct);
    }

    [Fact]
    public async Task GetStats_FromTheRepository()
    {
        var stats = new BillingStatsDto("2026-09", true, 100m, 50m, 50m, 0m, 1, 0);
        billing.GetStats(Ct).Returns(stats);

        Assert.Same(stats, Success(await service.GetStatsAsync(Ct)));
    }

    /// <summary>Lo que lanza el repositorio de Members si la afiliación no existe (su clase es interna de ese módulo).</summary>
    private sealed class FakeNotFoundException() : NotFoundException("Membership was not found.");
}
