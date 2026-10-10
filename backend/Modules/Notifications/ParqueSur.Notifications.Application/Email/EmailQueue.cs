using System.Threading.Channels;
using ParqueSur.Notifications.Contracts.Email;

namespace ParqueSur.Notifications.Application.Email;

/// <summary>Cola en memoria de los emails por enviar (la consume <see cref="EmailDispatcher"/>).</summary>
internal sealed class EmailQueue : IEmailSender
{
    private readonly Channel<EmailMessage> channel = Channel.CreateUnbounded<EmailMessage>(
        new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<EmailMessage> Reader => channel.Reader;

    public ValueTask SendAsync(EmailMessage message, CancellationToken cancellationToken) =>
        channel.Writer.WriteAsync(message, cancellationToken);
}
