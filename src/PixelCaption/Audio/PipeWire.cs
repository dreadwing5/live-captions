using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace PixelCaption.Audio;

/// <param name="Id">PipeWire's name for it, which stays the same.</param>
/// <param name="Name">The name people see.</param>
public sealed record SoundDevice(string Id, string Name);

/// <summary>Sound through the programs that come with PipeWire. They convert every device to the app's own format.</summary>
public static partial class PipeWire
{
    private const int BlockMilliseconds = 100;
    private const int BlockBytes = AudioFormat.SampleRate * BlockMilliseconds / 1000 * 2;
    private const string PlayedSound = "{ stream.capture.sink=true }";

    /// <summary>Made by a program, such as one that removes noise.</summary>
    private const string VirtualMicrophone = "Audio/Source/Virtual";

    /// <summary>Records the microphone with this id. An empty id means the default one, also when that changes.</summary>
    public static IAsyncEnumerable<byte[]> Microphone(string id, CancellationToken cancel) =>
        RecordAsync(id.Length == 0 ? [] : ["--target", id], cancel);

    /// <summary>Records what the default speakers play.</summary>
    public static IAsyncEnumerable<byte[]> Speakers(CancellationToken cancel) => RecordAsync(["-P", PlayedSound], cancel);

    public static IReadOnlyList<SoundDevice> Microphones()
    {
        using var list = Start("pw-cli", ["ls", "Node"]);
        return ReadMicrophones(list.StandardOutput.ReadToEnd());
    }

    /// <param name="list">What `pw-cli ls Node` prints: a line for each device, with its properties below.</param>
    public static IReadOnlyList<SoundDevice> ReadMicrophones(string list)
    {
        var found = new List<SoundDevice>();
        foreach (var device in DeviceStart().Split(list))
        {
            var properties = Property().Matches(device).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
            if (properties.GetValueOrDefault("media.class") is not ("Audio/Source" or VirtualMicrophone) || !properties.TryGetValue("node.name", out var id)) continue;
            found.Add(new SoundDevice(id, properties.GetValueOrDefault("node.description", id)));
        }
        return found;
    }

    private static async IAsyncEnumerable<byte[]> RecordAsync(string[] source, [EnumeratorCancellation] CancellationToken cancel)
    {
        using var recorder = Start("pw-record",
            [.. source, "--rate", $"{AudioFormat.SampleRate}", "--channels", "1", "--format", "s16", "--latency", $"{BlockMilliseconds}ms", "-"]);
        try
        {
            while (true)
            {
                var block = new byte[BlockBytes];
                if (await recorder.StandardOutput.BaseStream.ReadAtLeastAsync(block, BlockBytes, false, cancel) < BlockBytes)
                    throw new IOException("The sound stopped.");
                yield return block;
            }
        }
        finally
        {
            recorder.Kill();
        }
    }

    private static Process Start(string program, string[] arguments) =>
        Process.Start(new ProcessStartInfo(program, arguments) { RedirectStandardOutput = true })!;

    [GeneratedRegex(@"^\s*id \d+,", RegexOptions.Multiline)]
    private static partial Regex DeviceStart();

    [GeneratedRegex("""^\s*([\w.]+) = "(.*)"$""", RegexOptions.Multiline)]
    private static partial Regex Property();
}
