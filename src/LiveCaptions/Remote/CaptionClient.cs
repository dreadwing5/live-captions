using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using LiveCaptions.Speech;

namespace LiveCaptions.Remote;

public sealed class WrongCodeException() : Exception("Wrong pairing code");

public sealed class ServerBusyException() : Exception("The other computer is busy");

/// <summary>Sends audio to another computer running Live Captions and returns its captions.</summary>
public sealed class CaptionClient(string host, int port, string code)
{
    private static readonly TimeSpan ConnectLimit = TimeSpan.FromSeconds(12);

    public async IAsyncEnumerable<Caption> RunAsync(
        IAsyncEnumerable<byte[]> audio, Action onReady, [EnumeratorCancellation] CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(ConnectLimit);
        using var client = new TcpClient { NoDelay = true };
        await client.ConnectAsync(host, port, limit.Token);
        using var channel = await SecureChannel.OpenAsync(client.GetStream(), Pairing.Key(code), false, limit.Token);
        var messages = new MessageStream(channel);
        if ((await messages.ReceiveAsync(limit.Token)).Kind != MessageKind.Ready) throw new ServerBusyException();
        onReady();

        using var ended = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var sending = SendAudioAsync(messages, audio, ended);
        try
        {
            while (true)
            {
                (MessageKind Kind, byte[] Body) message;
                try
                {
                    message = await messages.ReceiveAsync(ended.Token);
                }
                catch (OperationCanceledException) when (sending.IsFaulted)
                {
                    await sending;
                    throw;
                }
                if (message.Kind == MessageKind.End) break;
                yield return new Caption(Encoding.UTF8.GetString(message.Body), message.Kind == MessageKind.Final);
            }
        }
        finally
        {
            await ended.CancelAsync();
            await ((Task)sending).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private static async Task SendAudioAsync(
        MessageStream messages, IAsyncEnumerable<byte[]> audio, CancellationTokenSource ended)
    {
        try
        {
            await foreach (var block in audio.WithCancellation(ended.Token))
                await messages.SendAsync(MessageKind.Audio, block, ended.Token);
            await messages.SendAsync(MessageKind.End, "", ended.Token);
        }
        catch
        {
            await ended.CancelAsync();
            throw;
        }
    }
}
