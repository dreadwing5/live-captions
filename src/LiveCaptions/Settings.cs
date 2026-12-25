using System.Text.Json;
using System.Text.Json.Serialization;
using LiveCaptions.Remote;
using LiveCaptions.Speech;

namespace LiveCaptions;

public enum ThemeName { Space, Dark, Light, Material }

public enum Sound { Microphone, Computer, Both }

public enum Placement { Floating, Top, Bottom }

public enum CaptionColour { Theme, White, Yellow, Green, Cyan, Black }

/// <summary>What the user chose, kept in one small file.</summary>
public sealed record Settings
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string Microphone { get; init; } = "";
    public Sound Sound { get; init; }
    public Quality Quality { get; init; } = Quality.Balanced;
    public string Words { get; init; } = "Claude, OBS, Unity, GitHub";
    public bool UseOtherComputer { get; init; }
    public string Address { get; init; } = "";
    public string OtherCode { get; init; } = "";
    public bool Share { get; init; }
    public string ShareCode { get; init; } = Pairing.NewCode();
    public ThemeName Theme { get; init; }
    public Placement Placement { get; init; }

    /// <summary>An installed font. Empty means the app's own.</summary>
    public string CaptionFont { get; init; } = "";
    public CaptionColour CaptionColour { get; init; }

    /// <summary>How see-through the background is, in percent. 100 shows only the words.</summary>
    public int Transparency { get; init; } = 100;

    /// <summary>Where recordings go. Empty means "Live Captions" in Documents.</summary>
    public string RecordingFolder { get; init; } = "";
    public int TextSize { get; init; } = 2;
    public bool InRecordings { get; init; }
    public int[] Window { get; init; } = [];

    /// <summary>True when only the look differs, so the captions can keep running.</summary>
    public bool ListensLike(Settings other) => this == other with
    {
        Theme = Theme, Placement = Placement, CaptionFont = CaptionFont, CaptionColour = CaptionColour,
        Transparency = Transparency, TextSize = TextSize, InRecordings = InRecordings, RecordingFolder = RecordingFolder, Window = Window,
    };

    public static Settings Load(string folder)
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathIn(folder)), Json) ?? new();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new();
        }
    }

    public void Save(string folder)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(PathIn(folder), JsonSerializer.Serialize(this, Json));
    }

    /// <summary>Splits "name", "name:port" or an IP address with a port.</summary>
    public static (string Host, int Port) ParseAddress(string address)
    {
        var parts = address.Trim().Split(':');
        return parts.Length == 2 && int.TryParse(parts[1], out var port)
            ? (parts[0], port)
            : (address.Trim(), CaptionServer.DefaultPort);
    }

    private static string PathIn(string folder) => Path.Combine(folder, "settings.json");
}
