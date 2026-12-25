using LiveCaptions.Audio;
using Whisper.net;

namespace LiveCaptions.Speech;

/// <summary>Finds where someone is speaking, with the small Silero model that ships in the app.</summary>
public sealed class SpeechDetector : IDisposable
{
    private readonly WhisperVadFactory factory;
    private readonly WhisperVadProcessor detector;
    private readonly Lock turn = new();

    public SpeechDetector()
    {
        using var model = typeof(SpeechDetector).Assembly.GetManifestResourceStream("silero-vad.bin")!;
        factory = WhisperVadFactory.FromStream(model);
        detector = factory.CreateBuilder().WithUseGpu(false)
            .WithMinSilenceDuration(TimeSpan.FromMilliseconds(500))
            .WithSpeechPadding(TimeSpan.FromMilliseconds(150)).Build();
    }

    public IReadOnlyList<SpeechSpan> Find(float[] audio)
    {
        lock (turn) return [.. detector.DetectSpeech(audio).Select(s => new SpeechSpan(ToSample(s.Start), ToSample(s.End)))];
    }

    private static int ToSample(TimeSpan time) => (int)(time.TotalSeconds * AudioFormat.SampleRate);

    public void Dispose()
    {
        detector.Dispose();
        factory.Dispose();
    }
}
