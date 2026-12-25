namespace LiveCaptions.Speech;

/// <param name="IsFinal">False while the words may still change.</param>
public readonly record struct Caption(string Text, bool IsFinal);
