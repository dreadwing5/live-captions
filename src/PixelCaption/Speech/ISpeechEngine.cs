namespace PixelCaption.Speech;

/// <summary>A stretch of speech, as sample positions in the audio it was found in.</summary>
public readonly record struct SpeechSpan(int Start, int End);

public interface ISpeechEngine
{
    IReadOnlyList<SpeechSpan> FindSpeech(float[] audio);

    /// <param name="final">False while the phrase is still being spoken.</param>
    Task<string> TranscribeAsync(float[] audio, bool final, CancellationToken cancel);
}
