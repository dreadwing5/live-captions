using System.Runtime.InteropServices;
using LiveCaptions.Audio;
using NAudio.Wave;

namespace LiveCaptions.Tests;

public class SoundTests
{
    private const int BlockBytes = 3200;

    [Theory]
    [InlineData(48000, 2)]
    [InlineData(44100, 8)]
    public void Computer_sound_keeps_its_pitch_and_level(int rate, int channels)
    {
        var mixer = new SoundMixer(WaveFormat.CreateIeeeFloatWaveFormat(rate, channels));
        var heard = new List<short>();
        for (var block = 0; block < 20; block++)
        {
            mixer.Add(Tone(rate, channels, block));
            var mixed = new byte[BlockBytes];
            mixer.MixInto(mixed);
            heard.AddRange(MemoryMarshal.Cast<byte, short>(mixed));
        }
        var steady = heard.Skip(8000).Take(16000).ToArray();
        var rises = steady.Zip(steady.Skip(1)).Count(p => p.First < 0 && p.Second >= 0);
        Assert.InRange(rises, 438, 442);
        Assert.InRange(steady.Max(), 0.45 * short.MaxValue, 0.55 * short.MaxValue);
    }

    [Fact]
    public void Nothing_playing_leaves_the_microphone_alone()
    {
        var mixer = new SoundMixer(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2));
        byte[] block = [1, 2, 3, 4];
        mixer.MixInto(block);
        Assert.Equal<byte>([1, 2, 3, 4], block);
    }

    [Fact]
    public void Loud_sounds_together_do_not_wrap_around()
    {
        var mixer = new SoundMixer(WaveFormat.CreateIeeeFloatWaveFormat(16000, 1));
        mixer.Add(MemoryMarshal.AsBytes(Enumerable.Repeat(0.9f, 8000).ToArray().AsSpan()));
        var block = MemoryMarshal.AsBytes(Enumerable.Repeat((short)30000, 1600).ToArray().AsSpan()).ToArray();
        mixer.MixInto(block);
        Assert.True(MemoryMarshal.Cast<byte, short>(block.AsSpan())[800..].ToArray().All(s => s == short.MaxValue));
    }

    private static byte[] Tone(int rate, int channels, int block)
    {
        var frames = rate / 10;
        var samples = Enumerable.Range(0, frames * channels)
            .Select(i => 0.5f * MathF.Sin(MathF.Tau * 440 * (block * frames + i / channels) / rate)).ToArray();
        return MemoryMarshal.AsBytes(samples.AsSpan()).ToArray();
    }
}
