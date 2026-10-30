using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Contracts.Repositories;

namespace ParqueSur.Billing.Persistence.Tests;

/// <summary>
/// Base de los tests: vacía la base al empezar y resuelve cada operación en un scope (DbContext) nuevo. El reloj arranca
/// el 27/09/2026: la cuota de septiembre vence el 10/09, así que ya está vencida; la de octubre todavía no existe.
/// </summary>
public abstract class BillingTest(BillingDatabaseFixture fixture) : IAsyncLifetime
{
    protected static readonly CancellationToken Ct = CancellationToken.None;
    protected static readonly Guid AdminId = Guid.NewGuid();
    protected static readonly DateOnly July = new(2026, 7, 1);
    protected static readonly DateOnly August = new(2026, 8, 1);
    protected static readonly DateOnly September = new(2026, 9, 1);

    protected BillingDatabaseFixture Fixture { get; } = fixture;

    public virtual async ValueTask InitializeAsync() => await Fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected Task<T> Billing<T>(Func<IBillingRepository, Task<T>> action) => Fixture.Run(action);

    private protected async Task<T> Db<T>(Func<BillingDbContext, Task<T>> action)
    {
        await using var scope = Fixture.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<BillingDbContext>());
    }

    /// <summary>Cuota social de <paramref name="planFee"/> y, si se indica, un deporte.</summary>
    protected static NewChargeDto NewCharge(Guid? membershipId = null, Guid? holderUserId = null, decimal planFee = 10000m, decimal? sportFee = null) =>
        new(membershipId ?? Guid.NewGuid(), holderUserId ?? Guid.NewGuid(),
        [
            new ChargeLineDto(ChargeLineKind.Plan, "Cuota social · Individual", planFee),
            .. sportFee is { } fee ? [new ChargeLineDto(ChargeLineKind.Sport, "Hockey · Juana Pérez", fee)] : Array.Empty<ChargeLineDto>(),
        ]);

    /// <summary>Genera a mano las cuotas de esos meses para la afiliación.</summary>
    protected async Task<NewChargeDto> WithCharges(NewChargeDto charge, params DateOnly[] months)
    {
        foreach (var month in months)
            await Billing(r => r.CreateCharge(month, charge, AdminId, Ct));
        return charge;
    }

    protected Task<AccountDataDto> Account(Guid membershipId) => Billing(r => r.GetAccount(membershipId, Ct));

    protected Task<Guid> Pay(Guid membershipId, decimal amount, DateOnly? paidOn = null) =>
        Billing(r => r.RegisterPayment(membershipId, new RegisterPaymentRequest(amount, PaymentMethod.Cash, paidOn, null), AdminId, Ct));
}
