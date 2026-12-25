using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading.Channels;
using LiveCaptions.Speech;

namespace LiveCaptions.Remote;

/// <summary>Transcribes for one other computer at a time, over an encrypted and paired connection.</summary>
public sealed class CaptionServer(ISpeechEngine engine, string code)
{
    public const int DefaultPort = 48765;
    private const int MaxQueuedBlocks = 300;
    private static readonly TimeSpan HandshakeLimit = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SilenceLimit = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan WrongCodeDelay = TimeSpan.FromSeconds(1);

    private readonly byte[] key = Pairing.Key(code);
    private readonly SemaphoreSlim session = new(1, 1);
    private readonly SemaphoreSlim handshake = new(1, 1);

    /// <param name="onListening">Told the port once connections are accepted.</param>
    public async Task RunAsync(IPAddress address, int port, Action<int> onListening, CancellationToken cancel)
    {
        using var listener = new TcpListener(address, port);
        listener.Start();
        onListening(((IPEndPoint)listener.LocalEndpoint).Port);
        while (true)
        {
            var client = await listener.AcceptTcpClientAsync(cancel);
            _ = ServeAsync(client, cancel);
        }
    }

    private async Task ServeAsync(TcpClient client, CancellationToken cancel)
    {
        try
        {
            using (client)
            {
                client.NoDelay = true;
                using var channel = await PairAsync(client.GetStream(), cancel);
                var messages = new MessageStream(channel);
                if (!await session.WaitAsync(0, cancel))
                {
                    await messages.SendAsync(MessageKind.Busy, "", cancel);
                    return;
                }
                try
                {
                    await CaptionAsync(messages, cancel);
                }
                finally
                {
                    session.Release();
                }
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or InvalidDataException
                                      or WrongCodeException or CryptographicException or SocketException)
        {
            // NOTE: The other computer went away or is not Live Captions. The next connection starts clean.
        }
    }

    private async Task<SecureChannel> PairAsync(Stream stream, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(HandshakeLimit);
        // NOTE: One attempt at a time, each wrong one costing a second, so the code cannot be guessed.
        await handshake.WaitAsync(limit.Token);
        try
        {
            return await SecureChannel.OpenAsync(stream, key, true, limit.Token);
        }
        catch (WrongCodeException)
        {
            await Task.Delay(WrongCodeDelay, cancel);
            throw;
        }
        finally
        {
            handshake.Release();
        }
    }

    private async Task CaptionAsync(MessageStream messages, CancellationToken cancel)
    {
        using var ended = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var audio = Channel.CreateBounded<byte[]>(
            new BoundedChannelOptions(MaxQueuedBlocks) { FullMode = BoundedChannelFullMode.DropOldest });
        await messages.SendAsync(MessageKind.Ready, "", cancel);
        var receiving = ReceiveAudioAsync(messages, audio.Writer, ended);
        try
        {
            await foreach (var caption in new SpeechSession(engine).RunAsync(audio.Reader, ended.Token))
            {
                if (caption is { Start: { } start, End: { } end })
                    await messages.SendAsync(MessageKind.Times, FormattableString.Invariant($"{start.Ticks} {end.Ticks}"), ended.Token);
                await messages.SendAsync(caption.IsFinal ? MessageKind.Final : MessageKind.Partial, caption.Text, ended.Token);
            }
            await messages.SendAsync(MessageKind.End, "", ended.Token);
        }
        finally
        {
            await ended.CancelAsync();
            await receiving;
        }
    }

    private static async Task ReceiveAudioAsync(
        MessageStream messages, ChannelWriter<byte[]> audio, CancellationTokenSource ended)
    {
        try
        {
            while (true)
            {
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(ended.Token);
                limit.CancelAfter(SilenceLimit);
                var (kind, body) = await messages.ReceiveAsync(limit.Token);
                if (kind == MessageKind.End) break;
                if (kind == MessageKind.Audio && body.Length % 2 == 0) audio.TryWrite(body);
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or InvalidDataException or CryptographicException)
        {
            await ended.CancelAsync();
        }
        finally
        {
            audio.TryComplete();
        }
    }
}
