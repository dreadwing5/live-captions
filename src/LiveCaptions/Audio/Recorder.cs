using System.Globalization;
using System.Runtime.CompilerServices;
using LiveCaptions.Speech;
using NAudio.Wave;

namespace LiveCaptions.Audio;

/// <summary>
/// Saves what the app hears and the captions with their times, only between <see cref="Start"/> and <see cref="Stop"/>.
/// </summary>
public sealed class Recorder(string defaultFolder)
{
    private const int BytesPerSecond = AudioFormat.SampleRate * 2;
    private const int BlocksBetweenSaves = 50;

    private readonly Lock turn = new();
    private WaveFileWriter? audio;
    private string path = "";
    private long recordedBytes, streamBytes, streamStartInFile;
    private int lines, unsavedBlocks;

    public string DefaultFolder { get; } = defaultFolder;

    /// <summary>Where the next recording goes.</summary>
    public string Folder { get; private set; } = defaultFolder;

    /// <param name="chosen">Empty means the default folder.</param>
    public void SaveIn(string chosen)
    {
        lock (turn) Folder = chosen.Length == 0 ? DefaultFolder : chosen;
    }

    public bool IsRecording { get { lock (turn) return audio is not null; } }
    public TimeSpan Length { get { lock (turn) return ToTime(recordedBytes); } }

    /// <summary>Raised when recording ends by itself, such as when the disk is full.</summary>
    public event Action? Failed;

    /// <returns>The folder of the new recording.</returns>
    public string Start()
    {
        lock (turn)
        {
            if (audio is not null) return path;
            var name = DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture);
            path = Path.Combine(Folder, name);
            for (var copy = 2; Directory.Exists(path); copy++) path = Path.Combine(Folder, $"{name} ({copy})");
            Directory.CreateDirectory(path);
            audio = new WaveFileWriter(Path.Combine(path, "audio.wav"), new WaveFormat(AudioFormat.SampleRate, 16, 1));
            (recordedBytes, lines, unsavedBlocks, streamStartInFile) = (0, 0, 0, -streamBytes);
            return path;
        }
    }

    /// <summary>Ends the audio. The caption for the last words may still arrive and is added to the transcript.</summary>
    /// <returns>The folder it was saved in.</returns>
    public string Stop()
    {
        lock (turn)
        {
            var ending = audio;
            audio = null;
            ending?.Dispose();
            return path;
        }
    }

    /// <summary>Passes audio through, keeping a copy while recording.</summary>
    public async IAsyncEnumerable<byte[]> Listen(
        IAsyncEnumerable<byte[]> source, [EnumeratorCancellation] CancellationToken cancel)
    {
        // NOTE: Caption times restart with each stream, such as after a reconnect, but the recording goes on.
        lock (turn) (streamBytes, streamStartInFile) = (0, recordedBytes);
        await foreach (var block in source.WithCancellation(cancel))
        {
            Keep(block);
            yield return block;
        }
    }

    private void Keep(byte[] block)
    {
        var failed = false;
        lock (turn)
        {
            streamBytes += block.Length;
            if (audio is null) return;
            try
            {
                audio.Write(block, 0, block.Length);
                recordedBytes += block.Length;
                // NOTE: Flushing also updates the file's length, so a crash loses seconds and not the recording.
                if (++unsavedBlocks % BlocksBetweenSaves == 0) audio.Flush();
            }
            catch (IOException)
            {
                failed = true;
                audio = null;
            }
        }
        if (failed) Failed?.Invoke();
    }

    public void Add(Caption caption)
    {
        if (caption is not { IsFinal: true, Text.Length: > 0, Start: { } start, End: { } end }) return;
        lock (turn)
        {
            var offset = ToTime(streamStartInFile);
            (start, end) = (start + offset, end + offset);
            var length = ToTime(recordedBytes);
            if (path.Length == 0 || end <= TimeSpan.Zero || start >= length) return;
            if (start < TimeSpan.Zero) start = TimeSpan.Zero;
            if (end > length) end = length;
            try
            {
                File.AppendAllText(Path.Combine(path, "transcript.txt"), $"[{start:hh\\:mm\\:ss}] {caption.Text}{Environment.NewLine}");
                File.AppendAllText(Path.Combine(path, "subtitles.srt"),
                    $"{++lines}\r\n{SrtTime(start)} --> {SrtTime(end)}\r\n{caption.Text}\r\n\r\n");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // NOTE: Another program has the transcript open. The audio still has these words.
            }
        }
    }

    private static string SrtTime(TimeSpan time) => time.ToString(@"hh\:mm\:ss\,fff", CultureInfo.InvariantCulture);

    private static TimeSpan ToTime(long bytes) => TimeSpan.FromSeconds((double)bytes / BytesPerSecond);
}
