using System.Text.RegularExpressions;

namespace PixelCaption.Speech;

/// <summary>Spots the lines Whisper makes up when it is given near-silence.</summary>
public static partial class InventedLines
{
    private const int MaxLength = 60;

    [GeneratedRegex(@"clos(ed|e) caption|subtitles? by|captions? by|amara\.org|www\.|thanks? (you )?for watching|see you (in the )?next (time|video)|^(thank you|you|bye)\W*$|^[\[(].*[\])]$", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();

    public static bool Match(string text) => text.Length < MaxLength && Pattern().IsMatch(text);
}
