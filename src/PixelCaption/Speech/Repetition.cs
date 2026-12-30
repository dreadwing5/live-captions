namespace PixelCaption.Speech;

/// <summary>Finds the loops Whisper can fall into, such as "make our life, make our life, make our life".</summary>
public static class Repetition
{
    private const int MaxPhraseWords = 12;
    private const int MinRepeats = 4;
    private const int MinRepeatedWords = 6;

    /// <summary>Returns the text with each loop cut down to one pass.</summary>
    public static string Collapse(string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var keys = words.Select(w => w.Trim(',', '.', '!', '?', ';', ':').ToLowerInvariant()).ToArray();
        var kept = new List<string>();
        for (var at = 0; at < words.Length;)
        {
            var (length, repeats) = LoopAt(keys, at);
            kept.AddRange(words.Skip(at).Take(length));
            at += length * repeats;
            if (repeats > 1 && at < words.Length && keys[at..].Length < length
                && keys[at..].SequenceEqual(keys.Skip(at - length).Take(keys.Length - at)))
                break;
        }
        return string.Join(' ', kept);
    }

    private static (int Length, int Repeats) LoopAt(string[] words, int at)
    {
        for (var length = 1; length <= MaxPhraseWords && at + length * MinRepeats <= words.Length; length++)
        {
            var repeats = 1;
            while (at + (repeats + 1) * length <= words.Length
                   && words.AsSpan(at, length).SequenceEqual(words.AsSpan(at + repeats * length, length)))
                repeats++;
            if (repeats >= MinRepeats && repeats * length >= MinRepeatedWords) return (length, repeats);
        }
        return (1, 1);
    }
}
