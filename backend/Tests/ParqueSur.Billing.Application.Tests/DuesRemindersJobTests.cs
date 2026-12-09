using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Billing.Application.Jobs;
using ParqueSur.Billing.Application.Notifications;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Testing;

namespace ParqueSur.Billing.Application.Tests;

public class DuesRemindersJobTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateOnly September = new(2026, 9, 1);

    private readonly TestClock clock = new();
    private readonly IBillingRepository billing = Substitute.For<IBillingRepository>();
    private readonly INotificationPublisher publisher = Substitute.For<INotificationPublisher>();
    private readonly DuesRemindersJob job;

    public DuesRemindersJobTests() =>
        job = new DuesRemindersJob(billing, new BillingNotifier(NullLogger<BillingNotifier>.Instance, publisher, clock.Club), clock.Club);

    private static DuesReminderDto Reminder(Guid holder, decimal balance, params PendingChargeDto[] previous) =>
        new(Guid.NewGuid(), Guid.NewGuid(), holder, "2026-09", new DateOnly(2026, 9, 10), balance, previous);

    private IReadOnlyList<NewNotification> Published() =>
        publisher.ReceivedCalls().SelectMany(c => (IReadOnlyCollection<NewNotification>)c.GetArguments()[0]!).ToList();

    [Fact]
    public async Task Run_NotifiesEachHolder_ByWhatsAppOrEmail_ThenMarksTheCharges()
    {
        var marta = Guid.NewGuid();
        var pedro = Guid.NewGuid();
        var withDebt = Reminder(marta, 45000m,
            new PendingChargeDto("2026-07", new DateOnly(2026, 7, 10), 42000m, true),
            new PendingChargeDto("2026-08", new DateOnly(2026, 8, 10), 42000m, true));
        var upToDate = Reminder(pedro, 30000.5m);
        billing.GetDueReminders(September, clock.Club.Today, Ct).Returns([withDebt, upToDate]);

        Assert.Equal(2, await job.RunAsync(Ct));

        var notifications = Published();
        Assert.Equal(2, notifications.Count);
        Assert.All(notifications, n => Assert.Equal((NotificationType.DuesReminder, "/membership", true, true), (n.Type, n.Link, n.SendEmail, n.SendWhatsApp)));
        var first = notifications.Single(n => n.UserId == marta);
        Assert.Equal("Cuota de septiembre: $ 45.000", first.Title);
        Assert.Equal("Vence el 10/09. Además tienes pendiente: julio $ 42.000, agosto $ 42.000. Total a pagar: $ 129.000.", first.Body);
        var second = notifications.Single(n => n.UserId == pedro);
        Assert.Equal(("Cuota de septiembre: $ 30.000,50", "Vence el 10/09."), (second.Title, second.Body));
        await billing.Received(1).MarkReminded(
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Order().SequenceEqual(new[] { withDebt.ChargeId, upToDate.ChargeId }.Order())), Ct);
    }

    [Fact]
    public async Task Run_NothingDue_DoesNothing()
    {
        billing.GetDueReminders(default, default, default).ReturnsForAnyArgs([]);

        Assert.Equal(0, await job.RunAsync(Ct));

        await publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default);
        await billing.DidNotReceiveWithAnyArgs().MarkReminded(default!, default);
    }

    [Fact]
    public async Task Run_PublishingFails_StillMarks_SoNobodyGetsItTwice()
    {
        billing.GetDueReminders(default, default, default).ReturnsForAnyArgs([Reminder(Guid.NewGuid(), 100m)]);
        publisher.PublishAsync(default!, default).ThrowsAsyncForAnyArgs(new InvalidOperationException("caído"));

        Assert.Equal(1, await job.RunAsync(Ct));

        await billing.ReceivedWithAnyArgs(1).MarkReminded(default!, default);
    }

    [Fact]
    public void Body_PreviousMonthsOfAnotherYear_CarryTheYear()
    {
        var reminder = new DuesReminderDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "2027-01", new DateOnly(2027, 1, 10), 45000m,
            [new PendingChargeDto("2026-12", new DateOnly(2026, 12, 10), 40000m, true)]);

        Assert.Equal("Vence el 10/01. Además tienes pendiente: diciembre 2026 $ 40.000. Total a pagar: $ 85.000.",
            BillingNotifier.DuesReminderBody(reminder, 2027));
        Assert.Equal("Cuota de enero: $ 45.000", BillingNotifier.DuesReminderTitle(reminder, 2027));
    }
}
