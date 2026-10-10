using System.Collections.Concurrent;
using ParqueSur.Notifications.Contracts.Email;

namespace ParqueSur.API.Tests;

/// <summary>Transporte de emails de los tests: guarda lo que la API manda (lo entrega el dispatcher, en segundo plano).</summary>
public sealed class EmailCapture : IEmailTransport
{
    private readonly ConcurrentQueue<EmailMessage> sent = new();

    public IReadOnlyList<EmailMessage> Sent => [.. sent];

    public Task DeliverAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public void Clear() => sent.Clear();

    /// <summary>Espera (hasta 5 s) el primer email que cumpla la condición.</summary>
    public async Task<EmailMessage> WaitFor(Func<EmailMessage, bool> predicate)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (true)
        {
            var message = sent.FirstOrDefault(predicate);
            if (message is not null)
                return message;
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"No email matched. Sent: {string.Join(" | ", sent.Select(m => $"{m.To}: {m.Subject}"))}");
            await Task.Delay(20);
        }
    }

    /// <summary>Da tiempo al dispatcher y comprueba que no se mandó ninguno que cumpla la condición.</summary>
    public async Task AssertNone(Func<EmailMessage, bool> predicate)
    {
        await Task.Delay(300);
        Assert.DoesNotContain(sent, m => predicate(m));
    }
}
