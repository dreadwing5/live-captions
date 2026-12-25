using System.Net;
using System.Runtime.CompilerServices;
using LiveCaptions.Remote;
using LiveCaptions.Speech;

namespace LiveCaptions.Tests;

public sealed class RemoteTests : IDisposable
{
    private const string Code = "ABCD-EFGH-2345";
    private readonly CancellationTokenSource stop = new(TimeSpan.FromSeconds(20));
    private readonly CaptionServer server = new(new FakeEngine(), Code);

    private async Task<int> Start()
    {
        var port = new TaskCompletionSource<int>();
        _ = server.RunAsync(IPAddress.Loopback, 0, port.SetResult, stop.Token);
        return await port.Task;
    }

    private static async IAsyncEnumerable<byte[]> Phrase([EnumeratorCancellation] CancellationToken cancel = default)
    {
        for (var i = 0; i < 8; i++)
        {
            yield return SpeechTests.Tone(0.4, i < 4);
            await Task.Delay(20, cancel);
        }
    }

    private static async IAsyncEnumerable<byte[]> Endless([EnumeratorCancellation] CancellationToken cancel = default)
    {
        while (true)
        {
            yield return SpeechTests.Tone(0.1, false);
            await Task.Delay(20, cancel);
        }
    }

    private async Task<List<Caption>> Ask(int port, string code)
    {
        var captions = new List<Caption>();
        await foreach (var c in new CaptionClient("127.0.0.1", port, code).RunAsync(Phrase(), () => { }, stop.Token))
            captions.Add(c);
        return captions;
    }

    [Fact]
    public async Task Captions_come_back_and_it_can_reconnect()
    {
        var port = await Start();
        for (var i = 0; i < 2; i++)
        {
            var said = (await Ask(port, "abcd efgh 2345")).Last(c => c.IsFinal);
            Assert.Equal("1.6s", said.Text);
            Assert.Equal(1.6, (said.End!.Value - said.Start!.Value).TotalSeconds, 2);
        }
    }

    [Fact]
    public async Task A_wrong_code_is_refused_and_the_right_one_still_works()
    {
        var port = await Start();
        await Assert.ThrowsAsync<WrongCodeException>(() => Ask(port, "ABCD-EFGH-2346"));
        Assert.NotEmpty(await Ask(port, Code));
    }

    [Fact]
    public async Task A_second_computer_is_told_it_is_busy_until_the_first_leaves()
    {
        var port = await Start();
        using var leave = new CancellationTokenSource();
        var ready = new TaskCompletionSource();
        var first = Task.Run(async () =>
        {
            await foreach (var _ in new CaptionClient("127.0.0.1", port, Code).RunAsync(Endless(), ready.SetResult, leave.Token)) { }
        });
        await ready.Task.WaitAsync(stop.Token);
        await Assert.ThrowsAsync<ServerBusyException>(() => Ask(port, Code));
        await leave.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        await Task.Delay(300);
        Assert.NotEmpty(await Ask(port, Code));
    }

    [Fact]
    public async Task Something_else_connecting_does_not_stop_the_server()
    {
        var port = await Start();
        using (var other = new System.Net.Sockets.TcpClient("127.0.0.1", port))
            await other.GetStream().WriteAsync("GET / HTTP/1.1\r\n\r\n"u8.ToArray());
        Assert.NotEmpty(await Ask(port, Code));
    }

    [Fact]
    public async Task Changed_or_replayed_messages_are_refused()
    {
        var (a, b, wire) = await Connect();
        await a.SendAsync("one"u8.ToArray(), stop.Token);
        var captured = wire.LastWrite;
        Assert.Equal("one"u8.ToArray(), await b.ReceiveAsync(stop.Token));
        await wire.WriteAsync(captured, stop.Token);
        await Assert.ThrowsAnyAsync<System.Security.Cryptography.CryptographicException>(() => b.ReceiveAsync(stop.Token));

        (a, b, wire) = await Connect();
        wire.Tamper = true;
        await a.SendAsync("two"u8.ToArray(), stop.Token);
        await Assert.ThrowsAnyAsync<System.Security.Cryptography.CryptographicException>(() => b.ReceiveAsync(stop.Token));
    }

    [Fact]
    public async Task Nothing_readable_is_sent()
    {
        var (a, _, wire) = await Connect();
        await a.SendAsync("the secret words"u8.ToArray(), stop.Token);
        Assert.Equal(-1, wire.LastWrite.AsSpan().IndexOf("secret"u8));
    }

    private async Task<(SecureChannel A, SecureChannel B, Wire Wire)> Connect()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var client = new System.Net.Sockets.TcpClient();
        await client.ConnectAsync((IPEndPoint)listener.LocalEndpoint, stop.Token);
        var accepted = await listener.AcceptTcpClientAsync(stop.Token);
        var wire = new Wire(client.GetStream());
        var key = Pairing.Key(Code);
        var opened = await Task.WhenAll(
            SecureChannel.OpenAsync(wire, key, false, stop.Token),
            SecureChannel.OpenAsync(accepted.GetStream(), key, true, stop.Token));
        return (opened[0], opened[1], wire);
    }

    /// <summary>A connection that remembers what was sent and can change it on the way.</summary>
    private sealed class Wire(Stream inner) : Stream
    {
        public byte[] LastWrite { get; private set; } = [];
        public bool Tamper { get; set; }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default) => inner.ReadAsync(buffer, cancel);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancel = default)
        {
            LastWrite = buffer.ToArray();
            var bytes = buffer.ToArray();
            if (Tamper) bytes[^1] ^= 1;
            return inner.WriteAsync(bytes, cancel);
        }
    }

    public void Dispose() => stop.Cancel();
}
