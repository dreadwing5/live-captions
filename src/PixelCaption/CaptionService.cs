using System.ComponentModel;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using PixelCaption.Audio;
using PixelCaption.Remote;
using PixelCaption.Speech;

namespace PixelCaption;

/// <summary>Runs the captions, here or on another computer, and starts again after a problem.</summary>
public sealed class CaptionService(ModelStore models, Recorder recorder, string? testFile)
{
    public const string Listening = "Listening";
    private const int MaxQueuedBlocks = 300;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

    private CancellationTokenSource stop = new();
    private Task running = Task.CompletedTask;

    public Recorder Recorder => recorder;

    public event Action<string>? StatusChanged;
    public event Action<Caption>? Captioned;
    public event Action? TestFileEnded;

    public async Task RestartAsync(Settings settings)
    {
        await StopAsync();
        stop = new CancellationTokenSource();
        var cancel = stop.Token;
        running = Task.Run(() => RunAsync(settings, cancel), CancellationToken.None);
    }

    public async Task StopAsync()
    {
        await stop.CancelAsync();
        await running;
    }

    private async Task RunAsync(Settings settings, CancellationToken cancel)
    {
        while (!cancel.IsCancellationRequested)
        {
            try
            {
                if (settings is { UseOtherComputer: true, Share: false }) await RunRemoteAsync(settings, cancel);
                else await RunWithEngineAsync(settings, cancel);
                TestFileEnded?.Invoke();
                return;
            }
            catch (Exception) when (cancel.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                StatusChanged?.Invoke($"{Explain(e)}, retrying");
                await Task.Delay(RetryDelay, cancel).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private static string Explain(Exception e) => e switch
    {
        WrongCodeException or ServerBusyException => e.Message,
        HttpRequestException => "The speech model could not be downloaded",
        InvalidDataException => e.Message.TrimEnd('.'),
        SocketException { SocketErrorCode: SocketError.AddressAlreadyInUse } => "Sharing is already running on this computer",
        SocketException or OperationCanceledException or EndOfStreamException
            => "The other computer cannot be reached",
        Win32Exception => "PipeWire's programs pw-record and pw-cli are missing",
        IOException => "The connection or sound stopped",
        _ => "Something went wrong",
    };

    private async Task RunRemoteAsync(Settings settings, CancellationToken cancel)
    {
        StatusChanged?.Invoke("Connecting to the other computer");
        var (host, port) = Settings.ParseAddress(settings.Address);
        var client = new CaptionClient(host, port, settings.OtherCode);
        await foreach (var caption in client.RunAsync(Listen(settings, cancel), () => StatusChanged?.Invoke(Listening), cancel))
            Show(caption);
    }

    private async Task RunWithEngineAsync(Settings settings, CancellationToken cancel)
    {
        using var engine = await LoadEngineAsync(settings, cancel);
        using var together = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var server = settings.Share ? new CaptionServer(engine, settings.ShareCode) : null;
        var sharing = server?.RunAsync(IPAddress.Any, CaptionServer.DefaultPort, _ => { }, together.Token);
        var captions = settings.UseOtherComputer
            ? RunRemoteAsync(settings, together.Token)
            : RunLocalAsync(settings, engine, together.Token);
        try
        {
            await await (sharing is null ? Task.WhenAny(captions) : Task.WhenAny(captions, sharing));
        }
        finally
        {
            await together.CancelAsync();
            await captions.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (sharing is not null) await sharing.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    public async Task<WhisperEngine> LoadEngineAsync(Settings settings, CancellationToken cancel)
    {
        var path = await models.GetAsync(SpeechModel.For(settings.Quality),
            percent => StatusChanged?.Invoke($"Downloading the speech model, {percent}%"), cancel);
        StatusChanged?.Invoke("Getting ready");
        var engine = new WhisperEngine(path, settings.Words);
        try
        {
            await engine.WarmUpAsync(cancel);
            return engine;
        }
        catch
        {
            engine.Dispose();
            throw;
        }
    }

    private async Task RunLocalAsync(Settings settings, ISpeechEngine engine, CancellationToken cancel)
    {
        var audio = Channel.CreateBounded<byte[]>(
            new BoundedChannelOptions(MaxQueuedBlocks) { FullMode = BoundedChannelFullMode.DropOldest });
        var recording = QueueAsync(Listen(settings, cancel), audio.Writer);
        StatusChanged?.Invoke(Listening);
        await foreach (var caption in new SpeechSession(engine).RunAsync(audio.Reader, cancel)) Show(caption);
        await recording;
    }

    private static async Task QueueAsync(IAsyncEnumerable<byte[]> source, ChannelWriter<byte[]> audio)
    {
        try
        {
            await foreach (var block in source) audio.TryWrite(block);
            audio.TryComplete();
        }
        catch (Exception e)
        {
            audio.TryComplete(e);
        }
    }

    private void Show(Caption caption)
    {
        recorder.Add(caption);
        Captioned?.Invoke(caption);
    }

    private IAsyncEnumerable<byte[]> Listen(Settings settings, CancellationToken cancel) =>
        recorder.Listen(Source(settings).ReadAsync(cancel), cancel);

    private IAudioSource Source(Settings settings) =>
        testFile is not null ? new WavFileSource(testFile) : settings.Sound switch
        {
            Sound.Computer => new ComputerSoundSource(new SilenceSource()),
            Sound.Both => new ComputerSoundSource(new MicrophoneSource(settings.Microphone)),
            _ => new MicrophoneSource(settings.Microphone),
        };
}
