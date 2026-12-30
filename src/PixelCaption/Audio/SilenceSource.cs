using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace PixelCaption.Audio;

/// <summary>Silent blocks at normal speed, to mix computer sound into when the microphone is not wanted.</summary>
public sealed class SilenceSource : IAudioSource
{
    private const int BlockMilliseconds = 100;

    public async IAsyncEnumerable<byte[]> ReadAsync([EnumeratorCancellation] CancellationToken cancel)
    {
        var clock = Stopwatch.StartNew();
        for (long block = 1; ; block++)
        {
            var due = TimeSpan.FromMilliseconds(block * BlockMilliseconds) - clock.Elapsed;
            if (due > TimeSpan.Zero) await Task.Delay(due, cancel);
            yield return new byte[AudioFormat.SampleRate * BlockMilliseconds / 1000 * 2];
        }
    }
}
