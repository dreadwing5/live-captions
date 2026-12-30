using System.Runtime.InteropServices;

namespace PixelCaption.Audio;

/// <summary>Takes sound as it arrives and adds it to steady blocks.</summary>
public sealed class SoundMixer
{
    private const int StartAfterSamples = AudioFormat.SampleRate / 5;
    private const int MaxWaitingSamples = AudioFormat.SampleRate;

    private readonly Lock turn = new();
    private readonly Queue<short> waiting = new();
    private bool flowing;

    public void Add(ReadOnlySpan<byte> sound)
    {
        lock (turn)
        {
            foreach (var sample in MemoryMarshal.Cast<byte, short>(sound)) waiting.Enqueue(sample);
        }
    }

    public void MixInto(byte[] block)
    {
        lock (turn)
        {
            // NOTE: The two clocks differ slightly. Dropping what piled up keeps captions from falling behind.
            if (waiting.Count > MaxWaitingSamples) waiting.Clear();
            // NOTE: Sound arrives in bursts. A short wait before starting avoids gaps in the middle of words.
            flowing |= waiting.Count >= StartAfterSamples;
            if (!flowing) return;
            foreach (ref var sample in MemoryMarshal.Cast<byte, short>(block.AsSpan()))
            {
                flowing = waiting.TryDequeue(out var added);
                if (!flowing) return;
                sample = (short)Math.Clamp(sample + added, short.MinValue, short.MaxValue);
            }
        }
    }
}
