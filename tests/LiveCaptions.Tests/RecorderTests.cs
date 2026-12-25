using System.Threading.Channels;
using LiveCaptions.Audio;
using LiveCaptions.Speech;
using NAudio.Wave;

namespace LiveCaptions.Tests;

public sealed class RecorderTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory().FullName;
    private readonly Recorder recorder;

    public RecorderTests() => recorder = new Recorder(folder);

    private async Task Hear(double seconds)
    {
        var channel = Channel.CreateUnbounded<byte[]>();
        for (var left = seconds; left > 0.001; left -= 0.1) channel.Writer.TryWrite(new byte[3200]);
        channel.Writer.Complete();
        await foreach (var _ in recorder.Listen(channel.Reader.ReadAllAsync(), default)) { }
    }

    private static Caption Said(string text, double start, double end) =>
        new(text, true) { Start = TimeSpan.FromSeconds(start), End = TimeSpan.FromSeconds(end) };

    [Fact]
    public async Task Nothing_is_saved_until_asked()
    {
        await Hear(2);
        recorder.Add(Said("private", 0, 1));
        Assert.Empty(Directory.GetFileSystemEntries(folder));
    }

    [Fact]
    public void Goes_to_the_chosen_folder_and_back_to_the_usual_one()
    {
        var chosen = Path.Combine(folder, "chosen");
        recorder.SaveIn(chosen);
        var path = recorder.Start();
        recorder.SaveIn("");
        Assert.Equal(path, recorder.Stop());
        Assert.Equal(chosen, Path.GetDirectoryName(path));
        Assert.True(File.Exists(Path.Combine(path, "audio.wav")));
        recorder.Start();
        Assert.Equal(folder, Path.GetDirectoryName(recorder.Stop()));
    }

    [Fact]
    public async Task Times_match_the_audio_file_after_a_late_start_and_a_reconnect()
    {
        var blocks = Channel.CreateUnbounded<byte[]>();
        await using var listening = recorder.Listen(blocks.Reader.ReadAllAsync(), default).GetAsyncEnumerator();
        async Task Pass(int count)
        {
            for (var i = 0; i < count; i++)
            {
                blocks.Writer.TryWrite(new byte[3200]);
                await listening.MoveNextAsync();
            }
        }
        await Pass(100);
        var path = recorder.Start();
        await Pass(50);
        recorder.Add(Said("before", 7, 9));
        recorder.Add(Said("across", 9, 11));
        recorder.Add(Said("first", 12, 14.5));
        await Hear(3);
        recorder.Add(Said("second", 1, 2));
        recorder.Stop();
        recorder.Add(Said("last words", 2.5, 4));
        recorder.Add(Said("after", 3.5, 4));

        Assert.Equal(["[00:00:00] across", "[00:00:02] first", "[00:00:06] second", "[00:00:07] last words"],
            File.ReadAllLines(Path.Combine(path, "transcript.txt")));
        var subtitles = File.ReadAllText(Path.Combine(path, "subtitles.srt"));
        Assert.Contains("2\r\n00:00:02,000 --> 00:00:04,500\r\nfirst\r\n\r\n", subtitles);
        Assert.Contains("4\r\n00:00:07,500 --> 00:00:08,000\r\nlast words", subtitles);
        using var audio = new WaveFileReader(Path.Combine(path, "audio.wav"));
        Assert.Equal(8, audio.TotalTime.TotalSeconds, 2);
    }

    public void Dispose()
    {
        recorder.Stop();
        Directory.Delete(folder, true);
    }
}
