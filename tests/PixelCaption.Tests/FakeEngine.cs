using PixelCaption.Speech;

namespace PixelCaption.Tests;

/// <summary>Treats loud samples as speech and answers with the length of what it heard.</summary>
internal sealed class FakeEngine(Func<float[], string>? answer = null) : ISpeechEngine
{
    public IReadOnlyList<SpeechSpan> FindSpeech(float[] audio)
    {
        var spans = new List<SpeechSpan>();
        for (int i = 0, start = -1; i <= audio.Length; i++)
        {
            var loud = i < audio.Length && audio[i] > 0.1f;
            if (loud && start < 0) start = i;
            if (loud || start < 0) continue;
            spans.Add(new SpeechSpan(start, i));
            start = -1;
        }
        return spans;
    }

    public Task<string> TranscribeAsync(float[] audio, bool final, CancellationToken cancel) =>
        Task.FromResult(answer?.Invoke(audio) ?? $"{audio.Length / 16000.0:F1}s");
}
