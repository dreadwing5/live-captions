using LiveCaptions.Audio;
using Whisper.net;
using Whisper.net.LibraryLoader;

namespace LiveCaptions.Speech;

/// <summary>Whisper on this computer: on the graphics card through Vulkan, or on the processor.</summary>
public sealed class WhisperEngine : ISpeechEngine, IDisposable
{
    private const int EncoderStepsPerSecond = 50;
    private const int MaxEncoderSteps = 1500;
    private const int PartialMarginSteps = 128;
    private const int FinalMarginSteps = 256;
    private const int MaxTokensPerSecond = 10;
    private const int SpareTokens = 16;
    private const float MaxNoSpeech = 0.6f;

    private readonly WhisperFactory whisper;
    private readonly SpeechDetector detector = new();
    private readonly string words;
    // NOTE: This computer's captions and a paired computer's can both ask at once, but Whisper takes one at a time.
    private readonly SemaphoreSlim turn = new(1, 1);

    static WhisperEngine() => RuntimeOptions.RuntimeLibraryOrder = [RuntimeLibrary.Vulkan, RuntimeLibrary.Cpu];

    public WhisperEngine(string modelPath, string words)
    {
        this.words = words;
        whisper = WhisperFactory.FromPath(modelPath);
    }

    /// <summary>The first run prepares the graphics card and is much slower than the rest.</summary>
    public Task WarmUpAsync(CancellationToken cancel) =>
        TranscribeAsync(new float[AudioFormat.SampleRate], false, cancel);

    public IReadOnlyList<SpeechSpan> FindSpeech(float[] audio) => detector.Find(audio);

    public async Task<string> TranscribeAsync(float[] audio, bool final, CancellationToken cancel)
    {
        await turn.WaitAsync(cancel);
        try
        {
            // NOTE: Whisper normally works through 30 seconds however short the phrase is. Limiting it to
            // the phrase is two to four times faster, but makes it more likely to loop.
            var steps = audio.Length * EncoderStepsPerSecond / AudioFormat.SampleRate
                        + (final ? FinalMarginSteps : PartialMarginSteps);
            var text = await RunAsync(audio, Math.Min(steps, MaxEncoderSteps), cancel);
            var clean = Repetition.Collapse(text);
            if (final && clean.Length < text.Length)
                clean = Repetition.Collapse(await RunAsync(audio, MaxEncoderSteps, cancel));
            return clean;
        }
        finally
        {
            turn.Release();
        }
    }

    private async Task<string> RunAsync(float[] audio, int encoderSteps, CancellationToken cancel)
    {
        var maxTokens = audio.Length * MaxTokensPerSecond / AudioFormat.SampleRate + SpareTokens;
        await using var run = whisper.CreateBuilder().WithLanguage("en").WithNoContext().WithPrompt(words)
            .WithTemperatureInc(0).WithAudioContextSize(encoderSteps).WithMaxTokensPerSegment(maxTokens).Build();
        var text = "";
        await foreach (var segment in run.ProcessAsync(audio, cancel))
            if (segment.NoSpeechProbability < MaxNoSpeech) text += segment.Text;
        return text.Trim();
    }

    public void Dispose()
    {
        detector.Dispose();
        whisper.Dispose();
    }
}
