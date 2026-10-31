using System.Threading.Channels;
using ParqueSur.Notifications.Contracts.WhatsApp;

namespace ParqueSur.Notifications.Application.WhatsApp;

/// <summary>Cola en memoria de los mensajes de WhatsApp por enviar (la consume <see cref="WhatsAppDispatcher"/>).</summary>
internal sealed class WhatsAppQueue
{
    private readonly Channel<WhatsAppMessage> channel = Channel.CreateUnbounded<WhatsAppMessage>(
        new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<WhatsAppMessage> Reader => channel.Reader;

    public ValueTask SendAsync(WhatsAppMessage message, CancellationToken cancellationToken) =>
        channel.Writer.WriteAsync(message, cancellationToken);
}
