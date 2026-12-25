using System.Runtime.InteropServices;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LiveCaptions.Audio;

/// <summary>Takes sound in any format as it arrives and adds it to steady 16 kHz mono blocks.</summary>
public sealed class SoundMixer
{
    private static readonly TimeSpan StartAfter = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan MaxWaiting = TimeSpan.FromSeconds(1);

    private readonly Lock turn = new();
    private readonly BufferedWaveProvider waiting;
    private readonly WdlResamplingSampleProvider converted;
    private bool flowing;

    public SoundMixer(WaveFormat format)
    {
        waiting = new BufferedWaveProvider(format, MaxWaiting * 2) { ReadFully = false, DiscardOnBufferOverflow = true };
        converted = new WdlResamplingSampleProvider(new Mono(waiting.ToSampleProvider()), AudioFormat.SampleRate);
    }

    public void Add(ReadOnlySpan<byte> sound)
    {
        lock (turn) waiting.AddSamples(sound);
    }

    public void MixInto(byte[] block)
    {
        lock (turn)
        {
            // NOTE: The two clocks differ slightly. Dropping what piled up keeps captions from falling behind.
            if (waiting.BufferedDuration > MaxWaiting) waiting.ClearBuffer();
            // NOTE: Sound arrives in bursts. A short wait before starting avoids gaps in the middle of words.
            flowing |= waiting.BufferedDuration >= StartAfter;
            if (!flowing) return;
            var samples = MemoryMarshal.Cast<byte, short>(block.AsSpan());
            var sound = new float[samples.Length];
            var count = converted.Read(sound);
            flowing = count == sound.Length;
            for (var i = 0; i < count; i++)
                samples[i] = (short)Math.Clamp(samples[i] + sound[i] * short.MaxValue, short.MinValue, short.MaxValue);
        }
    }

    private sealed class Mono(ISampleProvider source) : ISampleProvider
    {
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(source.WaveFormat.SampleRate, 1);

        public int Read(Span<float> buffer)
        {
            var channels = source.WaveFormat.Channels;
            var all = new float[buffer.Length * channels];
            var count = source.Read(all) / channels;
            for (var i = 0; i < count; i++)
            {
                var sum = 0f;
                for (var c = 0; c < channels; c++) sum += all[i * channels + c];
                buffer[i] = sum / channels;
            }
            return count;
        }
    }
}
