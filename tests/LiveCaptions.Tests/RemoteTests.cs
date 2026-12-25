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
        for (var i = 0; i < 2; i++) Assert.Equal("1.6s", (await Ask(port, "abcd efgh 2345")).Last(c => c.IsFinal).Text);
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
    public void A_proof_does_not_work_with_another_certificate()
    {
        var (key, nonce) = (Pairing.Key(Code), new byte[Pairing.NonceBytes]);
        Assert.False(Pairing.Same(Pairing.Proof(key, "client", [1], nonce, nonce), Pairing.Proof(key, "client", [2], nonce, nonce)));
        Assert.False(Pairing.Same(Pairing.Proof(key, "client", [1], nonce, nonce), Pairing.Proof(key, "server", [1], nonce, nonce)));
    }

    public void Dispose()
    {
        stop.Cancel();
        server.Dispose();
    }
}
