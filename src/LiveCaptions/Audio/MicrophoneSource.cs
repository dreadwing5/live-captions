using System.Runtime.CompilerServices;
using System.Threading.Channels;
using NAudio.Wave;

namespace LiveCaptions.Audio;

/// <summary>Records a Windows microphone. An empty or missing name means the default one.</summary>
public sealed class MicrophoneSource(string name) : IAudioSource
{
    private const int BlockMilliseconds = 100;
    private const int MaxQueuedBlocks = 50;

    public static IReadOnlyList<string> Names() =>
        [.. Enumerable.Range(0, WaveIn.DeviceCount).Select(i => WaveIn.GetCapabilities(i).ProductName)];

    public async IAsyncEnumerable<byte[]> ReadAsync([EnumeratorCancellation] CancellationToken cancel)
    {
        var blocks = Channel.CreateBounded<byte[]>(
            new BoundedChannelOptions(MaxQueuedBlocks) { FullMode = BoundedChannelFullMode.DropOldest });
        var device = name.Length == 0 ? -1 : Names().ToList().IndexOf(name);
        using var mic = new WaveIn
        {
            DeviceNumber = device,
            WaveFormat = new WaveFormat(AudioFormat.SampleRate, 16, 1),
            BufferMilliseconds = BlockMilliseconds,
        };
        mic.DataAvailable += (_, e) => blocks.Writer.TryWrite(e.Buffer[..e.BytesRecorded].ToArray());
        mic.RecordingStopped += (_, e) => blocks.Writer.TryComplete(e.Exception ?? new IOException("The microphone stopped."));
        mic.StartRecording();
        await foreach (var block in blocks.Reader.ReadAllAsync(cancel)) yield return block;
    }
}
