using System.Collections.Concurrent;
using ParqueSur.Notifications.Contracts.WhatsApp;

namespace ParqueSur.API.Tests;

/// <summary>Transporte de WhatsApp de los tests: guarda lo que la API manda (lo entrega el dispatcher, en segundo plano).</summary>
public sealed class WhatsAppCapture : IWhatsAppTransport
{
    private readonly ConcurrentQueue<WhatsAppMessage> sent = new();

    public IReadOnlyList<WhatsAppMessage> Sent => [.. sent];

    public Task DeliverAsync(WhatsAppMessage message, CancellationToken cancellationToken)
    {
        sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public void Clear() => sent.Clear();

    /// <summary>Espera (hasta 5 s) el primer mensaje que cumpla la condición.</summary>
    public async Task<WhatsAppMessage> WaitFor(Func<WhatsAppMessage, bool> predicate)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (true)
        {
            var message = sent.FirstOrDefault(predicate);
            if (message is not null)
                return message;
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"No WhatsApp message matched. Sent: {string.Join(" | ", sent.Select(m => m.To))}");
            await Task.Delay(20);
        }
    }

    /// <summary>Da tiempo al dispatcher y comprueba que no se mandó ninguno que cumpla la condición.</summary>
    public async Task AssertNone(Func<WhatsAppMessage, bool> predicate)
    {
        await Task.Delay(300);
        Assert.DoesNotContain(sent, m => predicate(m));
    }
}
