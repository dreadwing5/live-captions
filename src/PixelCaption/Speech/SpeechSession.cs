using System.Runtime.CompilerServices;
using System.Threading.Channels;
using PixelCaption.Audio;

namespace PixelCaption.Speech;

/// <summary>Cuts a stream of audio into phrases and turns each one into captions.</summary>
public sealed class SpeechSession(ISpeechEngine engine)
{
    private const int Second = AudioFormat.SampleRate;
    private const double PhraseEndSilenceSeconds = 0.6;
    private const int MaxPhraseSeconds = 14;
    private const double KeepBeforeSpeechSeconds = 0.5;
    private const double MinNewAudioSeconds = 0.3;

    public async IAsyncEnumerable<Caption> RunAsync(
        ChannelReader<byte[]> audio, [EnumeratorCancellation] CancellationToken cancel)
    {
        var buffer = new List<float>();
        var fresh = 0;
        var removed = 0L;
        var shown = "";
        var open = true;
        var behind = false;
        while (open || buffer.Count > 0)
        {
            if (open && !behind) open = await audio.WaitToReadAsync(cancel);
            // NOTE: Take no more than one phrase at a time, or audio that piled up becomes a single huge phrase.
            while (buffer.Count < MaxPhraseSeconds * Second && audio.TryRead(out var block))
            {
                buffer.AddRange(AudioFormat.ToFloat(block));
                fresh += block.Length / 2;
            }
            var full = buffer.Count >= MaxPhraseSeconds * Second;
            if (open && !behind && !full && fresh < MinNewAudioSeconds * Second) continue;
            fresh = 0;
            behind = false;

            var heard = buffer.ToArray();
            var spans = heard.Length == 0 ? [] : engine.FindSpeech(heard);
            if (spans.Count == 0)
            {
                var silence = open ? Math.Max(0, heard.Length - (int)(KeepBeforeSpeechSeconds * Second)) : heard.Length;
                buffer.RemoveRange(0, silence);
                removed += silence;
                if (shown.Length > 0) yield return new Caption(shown = "", false);
                continue;
            }

            var last = 0;
            while (last + 1 < spans.Count && spans[last + 1].Start - spans[last].End <= PhraseEndSilenceSeconds * Second) last++;
            var start = spans[0].Start;
            var end = Math.Min(spans[last].End, heard.Length);
            var ended = !open || last + 1 < spans.Count || heard.Length - end > PhraseEndSilenceSeconds * Second
                        || full;
            if (ended)
            {
                var text = await engine.TranscribeAsync(heard[start..end], true, cancel);
                if (InventedLines.Match(text)) text = "";
                if (text.Length > 0) yield return new Caption(text, true) { Start = At(removed + start), End = At(removed + end) };
                else if (shown.Length > 0) yield return new Caption("", false);
                buffer.RemoveRange(0, end);
                removed += end;
                shown = "";
                behind = buffer.Count > PhraseEndSilenceSeconds * Second;
            }
            else
            {
                var text = await engine.TranscribeAsync(heard[start..], false, cancel);
                if (text.Length > 0 && text != shown && !InventedLines.Match(text))
                    yield return new Caption(shown = text, false);
            }
        }
    }

    private static TimeSpan At(long sample) => TimeSpan.FromSeconds((double)sample / Second);
}
