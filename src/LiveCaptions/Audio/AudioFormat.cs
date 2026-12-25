using System.Runtime.InteropServices;

namespace LiveCaptions.Audio;

/// <summary>All audio in the app is 16 kHz mono, which is what Whisper expects.</summary>
public static class AudioFormat
{
    public const int SampleRate = 16000;

    public static float[] ToFloat(ReadOnlySpan<byte> pcm16)
    {
        var samples = MemoryMarshal.Cast<byte, short>(pcm16);
        var result = new float[samples.Length];
        for (var i = 0; i < result.Length; i++) result[i] = samples[i] / 32768f;
        return result;
    }
}
