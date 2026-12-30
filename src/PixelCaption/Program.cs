using System.Net;
using Avalonia;
using PixelCaption.Audio;
using PixelCaption.Remote;
using PixelCaption.Speech;
using PixelCaption.UI;

namespace PixelCaption;

public static class Program
{
    public static int Main(string[] args)
    {
        var data = Option(args, "--data");
        var folder = data ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "pixel-caption");
        var recordings = data is not null ? Path.Combine(data, "recordings") : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify), "Pixel Caption");
        var service = new CaptionService(new ModelStore(Path.Combine(folder, "models")), new Recorder(recordings), Option(args, "--test-file"));
        if (args.Contains("--server")) return ServeAsync(service, folder, args).GetAwaiter().GetResult();

        // NOTE: Other data means a second app on purpose, such as for a test.
        var alone = data is null;
        if (alone && RunningApp.Tell(args.Contains("--toggle") ? RunningApp.ShowOrHide : RunningApp.Show)) return 0;
        return AppBuilder.Configure(() => new App(service, folder, alone)).UsePlatformDetect().StartWithClassicDesktopLifetime([]);
    }

    private static string? Option(string[] args, string name)
    {
        var at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
    }

    /// <summary>Transcribes for another computer without showing a window.</summary>
    private static async Task<int> ServeAsync(CaptionService service, string folder, string[] args)
    {
        var settings = Settings.Load(folder);
        if (Option(args, "--quality") is { } name)
        {
            if (!Enum.TryParse<Quality>(name, true, out var quality))
            {
                Console.Error.WriteLine("Quality is fast, balanced or best.");
                return 2;
            }
            settings = settings with { Quality = quality };
        }
        settings.Save(folder);
        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            stop.Cancel();
        };
        // NOTE: A program can go on running after an SSH session drops. Closed input is the only sign of it.
        if (args.Contains("--stop-with-input"))
            _ = Task.Run(async () =>
            {
                await Console.OpenStandardInput().CopyToAsync(Stream.Null);
                await stop.CancelAsync();
            });
        service.StatusChanged += Console.WriteLine;
        try
        {
            using var engine = await service.LoadEngineAsync(settings, stop.Token);
            var server = new CaptionServer(engine, settings.ShareCode);
            var address = args.Contains("--lan") ? IPAddress.Any : IPAddress.Loopback;
            await server.RunAsync(address, CaptionServer.DefaultPort,
                port => Console.WriteLine($"Ready on port {port}. Pairing code: {settings.ShareCode}"), stop.Token);
        }
        catch (OperationCanceledException)
        {
            return 0;
        }
        catch (Exception e) when (e is IOException or HttpRequestException or InvalidDataException or System.Net.Sockets.SocketException)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
        return 0;
    }
}
