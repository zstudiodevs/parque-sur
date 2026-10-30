using NSubstitute;
using ParqueSur.Billing.Application.Jobs;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Members.Contracts.Billing;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Testing;

namespace ParqueSur.Billing.Application.Tests;

public class MonthlyChargesJobTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateOnly September = new(2026, 9, 1);

    private readonly TestClock clock = new();
    private readonly IBillingRepository billing = Substitute.For<IBillingRepository>();
    private readonly IMembershipFees fees = Substitute.For<IMembershipFees>();
    private readonly MonthlyChargesJob job;

    public MonthlyChargesJobTests() => job = new MonthlyChargesJob(billing, fees, clock.Club);

    [Fact]
    public async Task Run_GeneratesTheCurrentMonthForTheActiveMemberships()
    {
        var holder = Guid.NewGuid();
        var membership = new MembershipFeesDto(Guid.NewGuid(), MembershipStatus.Active, holder, "Marta Gómez",
            [new FeeLineDto(FeeLineKind.Plan, "Cuota social · Individual", 30000m), new FeeLineDto(FeeLineKind.Sport, "Hockey · Marta Gómez", 12000m)],
            42000m);
        fees.GetActive(Ct).Returns([membership]);
        billing.GeneratePeriod(default, default!, default).ReturnsForAnyArgs(1);

        Assert.Equal(1, await job.RunAsync(Ct));

        await billing.Received(1).GeneratePeriod(
            September,
            Arg.Is<IReadOnlyList<NewChargeDto>>(charges => charges.Single().MembershipId == membership.MembershipId
                && charges.Single().HolderUserId == holder
                && charges.Single().Lines.Select(l => l.Kind).SequenceEqual(new[] { ChargeLineKind.Plan, ChargeLineKind.Sport })),
            Ct);
    }

    [Fact]
    public async Task Run_MonthAlreadyGenerated_DoesNotReadTheMemberships()
    {
        billing.IsPeriodGenerated(September, Ct).Returns(true);

        Assert.Equal(0, await job.RunAsync(Ct));

        await fees.DidNotReceiveWithAnyArgs().GetActive(default);
        await billing.DidNotReceiveWithAnyArgs().GeneratePeriod(default, default!, default);
    }

    [Fact]
    public async Task Run_UsesTheClubDate()
    {
        // 30/09 a las 22:00 en Argentina: en UTC ya es 1/10, pero en el club todavía es septiembre
        clock.SetUtcNow(new DateTime(2026, 10, 1, 1, 0, 0));
        fees.GetActive(Ct).Returns([]);

        await job.RunAsync(Ct);

        await billing.Received(1).GeneratePeriod(September, Arg.Any<IReadOnlyList<NewChargeDto>>(), Ct);
    }
}
