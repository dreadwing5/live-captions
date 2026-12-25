using System.Buffers.Binary;
using System.Text;

namespace LiveCaptions.Remote;

public enum MessageKind : byte { Audio = 1, Ready = 2, Partial = 3, Final = 4, Busy = 5, End = 6 }

/// <summary>Sends and receives messages: one byte for the kind, four for the length, then the body.</summary>
public sealed class MessageStream(Stream stream)
{
    private const int HeaderBytes = 5;
    private const int MaxBodyBytes = 1 << 16;
    private readonly SemaphoreSlim sending = new(1, 1);

    public Task SendAsync(MessageKind kind, string text, CancellationToken cancel) =>
        SendAsync(kind, Encoding.UTF8.GetBytes(text), cancel);

    public async Task SendAsync(MessageKind kind, ReadOnlyMemory<byte> body, CancellationToken cancel)
    {
        var message = new byte[HeaderBytes + body.Length];
        message[0] = (byte)kind;
        BinaryPrimitives.WriteInt32LittleEndian(message.AsSpan(1), body.Length);
        body.CopyTo(message.AsMemory(HeaderBytes));
        await sending.WaitAsync(cancel);
        try
        {
            await stream.WriteAsync(message, cancel);
            await stream.FlushAsync(cancel);
        }
        finally
        {
            sending.Release();
        }
    }

    public async Task<(MessageKind Kind, byte[] Body)> ReceiveAsync(CancellationToken cancel)
    {
        var header = new byte[HeaderBytes];
        await stream.ReadExactlyAsync(header, cancel);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(1));
        if (length is < 0 or > MaxBodyBytes) throw new InvalidDataException("Unexpected message size.");
        var body = new byte[length];
        await stream.ReadExactlyAsync(body, cancel);
        return ((MessageKind)header[0], body);
    }
}
