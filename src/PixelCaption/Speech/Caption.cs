namespace PixelCaption.Speech;

/// <param name="IsFinal">False while the words may still change.</param>
public readonly record struct Caption(string Text, bool IsFinal)
{
    /// <summary>When the words were said, counted from the start of the audio. Only final captions have it.</summary>
    public TimeSpan? Start { get; init; }
    public TimeSpan? End { get; init; }
}
