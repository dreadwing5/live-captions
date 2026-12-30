using System.Threading.Channels;
using PixelCaption.Speech;

namespace PixelCaption.Tests;

public class SpeechTests
{
    internal static byte[] Tone(double seconds, bool loud)
    {
        var bytes = new byte[(int)(seconds * 16000) * 2];
        if (loud) for (var i = 1; i < bytes.Length; i += 2) bytes[i] = 0x40;
        return bytes;
    }

    private static async Task<List<Caption>> Run(ISpeechEngine engine, params (double Seconds, bool Loud)[] parts)
    {
        var channel = Channel.CreateBounded<byte[]>(1);
        var feeding = Task.Run(async () =>
        {
            foreach (var (seconds, loud) in parts)
                for (var left = seconds; left > 0.001; left -= 0.4)
                    await channel.Writer.WriteAsync(Tone(Math.Min(0.4, left), loud));
            channel.Writer.Complete();
        });
        var captions = new List<Caption>();
        await foreach (var c in new SpeechSession(engine).RunAsync(channel.Reader, default)) captions.Add(c);
        await feeding;
        return captions;
    }

    [Fact]
    public async Task A_pause_ends_the_phrase()
    {
        var captions = await Run(new FakeEngine(), (0.8, false), (2, true), (1.6, false), (1.2, true), (1.6, false));
        Assert.Equal(["2.0s", "1.2s"], captions.Where(c => c.IsFinal).Select(c => c.Text));
    }

    [Fact]
    public async Task Captions_know_when_they_were_said()
    {
        var finals = (await Run(new FakeEngine(), (3.2, false), (2, true), (1.6, false), (1.2, true), (1.6, false))).Where(c => c.IsFinal).ToList();
        Assert.Equal([3.2, 6.8], finals.Select(c => Math.Round(c.Start!.Value.TotalSeconds, 2)));
        Assert.Equal([5.2, 8.0], finals.Select(c => Math.Round(c.End!.Value.TotalSeconds, 2)));
    }

    [Fact]
    public async Task Words_show_while_still_speaking()
    {
        var channel = Channel.CreateUnbounded<byte[]>();
        channel.Writer.TryWrite(Tone(1, true));
        await using var captions = new SpeechSession(new FakeEngine()).RunAsync(channel.Reader, default).GetAsyncEnumerator();
        await captions.MoveNextAsync();
        Assert.Equal(new Caption("1.0s", false), captions.Current);
    }

    [Fact]
    public async Task Speech_at_the_very_end_is_kept() =>
        Assert.Equal("2.0s", (await Run(new FakeEngine(), (2, true))).Last(c => c.IsFinal).Text);

    [Fact]
    public async Task A_long_phrase_is_split()
    {
        var finals = (await Run(new FakeEngine(), (32, true))).Where(c => c.IsFinal).ToList();
        Assert.True(finals.Count >= 3);
        Assert.Equal(32, finals.Sum(c => double.Parse(c.Text.TrimEnd('s'))), 0.5);
    }

    [Fact]
    public async Task Keeps_going_when_a_phrase_only_just_fills_the_buffer()
    {
        var channel = Channel.CreateUnbounded<byte[]>();
        channel.Writer.TryWrite(Tone(13.9, true));
        await using var captions = new SpeechSession(new FakeEngine()).RunAsync(channel.Reader, default).GetAsyncEnumerator();
        await captions.MoveNextAsync();
        for (var i = 0; i < 10; i++) channel.Writer.TryWrite(Tone(0.1, true));
        await Task.Run(async () => await captions.MoveNextAsync()).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(("14.0s", true), (captions.Current.Text, captions.Current.IsFinal));
    }

    [Fact]
    public async Task Silence_gives_nothing() => Assert.Empty(await Run(new FakeEngine(), (5, false)));

    [Fact]
    public async Task Invented_lines_are_dropped() =>
        Assert.Empty(await Run(new FakeEngine(_ => "Closed Captioning by www.microsoft.com"), (1, true), (1.6, false)));

    [Theory]
    [InlineData("Thank you.", true)]
    [InlineData("[BLANK_AUDIO]", true)]
    [InlineData("Thanks for watching!", true)]
    [InlineData("Thank you for the pull request.", false)]
    [InlineData("Can you see the boss?", false)]
    public void Knows_invented_lines(string text, bool invented) => Assert.Equal(invented, InventedLines.Match(text));

    [Theory]
    [InlineData("So now we can make our life, make our life, make our life, make our life, make our", "So now we can make our life,")]
    [InlineData("software name, software name, software name, software name.", "software name,")]
    [InlineData("no no no no, that is wrong", "no no no no, that is wrong")]
    [InlineData("It went from 2.5 to 8 and it went well", "It went from 2.5 to 8 and it went well")]
    public void Cuts_loops_down_to_one_pass(string text, string expected) => Assert.Equal(expected, Repetition.Collapse(text));
}
