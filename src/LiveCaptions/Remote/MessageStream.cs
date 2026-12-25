using System.Text;

namespace LiveCaptions.Remote;

public enum MessageKind : byte { Audio = 1, Ready = 2, Partial = 3, Final = 4, Busy = 5, End = 6, Times = 7 }

/// <summary>Messages over a secure channel: one byte for the kind, then the body.</summary>
public sealed class MessageStream(SecureChannel channel)
{
    public Task SendAsync(MessageKind kind, string text, CancellationToken cancel) =>
        SendAsync(kind, Encoding.UTF8.GetBytes(text), cancel);

    public Task SendAsync(MessageKind kind, byte[] body, CancellationToken cancel) =>
        channel.SendAsync((byte[])[(byte)kind, .. body], cancel);

    public async Task<(MessageKind Kind, byte[] Body)> ReceiveAsync(CancellationToken cancel)
    {
        var message = await channel.ReceiveAsync(cancel);
        return message.Length == 0
            ? throw new InvalidDataException("Empty message.")
            : ((MessageKind)message[0], message[1..]);
    }
}
