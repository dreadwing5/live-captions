using System.Text.Json;
using System.Text.Json.Serialization;
using LiveCaptions.Remote;
using LiveCaptions.Speech;

namespace LiveCaptions;

public enum ThemeName { Space, Dark, Light }

/// <summary>What the user chose, kept in one small file.</summary>
public sealed record Settings
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string Microphone { get; init; } = "";
    public Quality Quality { get; init; } = Quality.Balanced;
    public string Words { get; init; } = "Claude, OBS, Unity, GitHub";
    public bool UseOtherComputer { get; init; }
    public string Address { get; init; } = "";
    public string OtherCode { get; init; } = "";
    public bool Share { get; init; }
    public string ShareCode { get; init; } = Pairing.NewCode();
    public ThemeName Theme { get; init; }
    public int Backdrop { get; init; }
    public int TextSize { get; init; } = 2;
    public bool InRecordings { get; init; }
    public int[] Window { get; init; } = [];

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
