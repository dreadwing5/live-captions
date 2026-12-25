using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace LiveCaptions.Audio;

/// <summary>Plays a WAV file at normal speed in place of the microphone, for testing.</summary>
public sealed class WavFileSource(string path) : IAudioSource
{
    private const int BlockBytes = AudioFormat.SampleRate / 10 * 2;

    public async IAsyncEnumerable<byte[]> ReadAsync([EnumeratorCancellation] CancellationToken cancel)
    {
        var data = ReadPcm(await File.ReadAllBytesAsync(path, cancel));
        var clock = Stopwatch.StartNew();
        for (var at = 0; at < data.Length; at += BlockBytes)
        {
            var block = data.Slice(at, Math.Min(BlockBytes, data.Length - at)).ToArray();
            var due = TimeSpan.FromSeconds((at + block.Length) / 2.0 / AudioFormat.SampleRate) - clock.Elapsed;
            if (due > TimeSpan.Zero) await Task.Delay(due, cancel);
            yield return block;
        }
    }

    private static ReadOnlyMemory<byte> ReadPcm(byte[] file)
    {
        for (var at = 12; at + 8 <= file.Length;)
        {
            var size = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at + 4));
            var body = at + 8;
            if (file.AsSpan(at, 4).SequenceEqual("fmt "u8))
            {
                var format = file.AsSpan(body);
                if (BinaryPrimitives.ReadInt16LittleEndian(format[2..]) != 1
                    || BinaryPrimitives.ReadInt32LittleEndian(format[4..]) != AudioFormat.SampleRate
                    || BinaryPrimitives.ReadInt16LittleEndian(format[14..]) != 16)
                    throw new InvalidDataException("The WAV file must be 16 kHz, mono, 16-bit.");
            }
            if (file.AsSpan(at, 4).SequenceEqual("data"u8))
                return file.AsMemory(body, Math.Min(size, file.Length - body));
            at = body + size + (size & 1);
        }
        throw new InvalidDataException("The WAV file has no audio.");
    }
}
