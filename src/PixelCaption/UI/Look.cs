using Avalonia;
using Avalonia.Media;

namespace PixelCaption.UI;

/// <summary>The colours of one theme. Page is the panel, Line its edge, Chip a raised part and Bar the accent.</summary>
internal sealed record Palette(bool IsLight, string Page, string Line, string Chip, string Ink, string Mid, string Bar);

/// <summary>The colours, fonts and shapes of the chosen theme. They are Pixel PDF's: Dusk is light and Lo-fi dark.</summary>
internal static class Look
{
    private const double Corner = 4, LineWidth = 2;

    /// <summary>How far the hard shadow of a panel reaches to the right and down.</summary>
    public const double Shadow = 4;

    private static readonly Palette Dusk = new(true, "#fffefa", "#e8e6e2", "#f1efea", "#242329", "#64636b", "#b4532f");
    private static readonly Palette LoFi = new(false, "#2a1c1f", "#4b3539", "#39272a", "#f6e7d3", "#c8ad9a", "#eda766");
    private static readonly Color DarkEdge = Color.Parse("#100c1c");

    private static Palette palette = Dusk;

    /// <summary>For titles. Everything else uses the desktop's own font.</summary>
    public static readonly FontFamily TitleFont = new("avares://pixel-caption/Assets/Gelasio.ttf#Gelasio");

    public static Color Page => Color.Parse(palette.Page);
    public static Color Line => Color.Parse(palette.Line);
    public static Color Chip => Color.Parse(palette.Chip);
    public static Color Ink => Color.Parse(palette.Ink);
    public static Color Mid => Color.Parse(palette.Mid);
    public static Color Bar => Color.Parse(palette.Bar);

    /// <summary>What a control stands on: ink over the page, 10% at rest, 15% under the mouse and 30% while pressed.</summary>
    public static Color Raised(double share) => new((byte)Math.Round(share * 255), Ink.R, Ink.G, Ink.B);

    public static bool IsLight => palette.IsLight;

    public static void Use(ThemeName theme) => palette = theme == ThemeName.LoFi ? LoFi : Dusk;

    /// <summary>
    /// The colours for words: the theme's, or a chosen colour. The edge keeps them readable on anything. Words without a panel behind
    /// them are light in both themes, as dark ones get lost on a dark window.
    /// </summary>
    public static (Color Text, Color Older, Color Unfinished, Color Edge) Words(CaptionColour colour, bool onPanel)
    {
        if (colour == CaptionColour.Theme)
        {
            var theme = onPanel ? palette : LoFi;
            return (Color.Parse(theme.Ink), Color.Parse(theme.Mid), Color.Parse(theme.Bar), theme.IsLight ? Color.Parse(theme.Page) : DarkEdge);
        }
        var text = colour switch
        {
            CaptionColour.White => Colors.White,
            CaptionColour.Yellow => Color.Parse("#ffe14d"),
            CaptionColour.Green => Color.Parse("#6dff8a"),
            CaptionColour.Cyan => Color.Parse("#5ef0ff"),
            _ => Colors.Black,
        };
        var (rest, edge) = colour == CaptionColour.Black ? (Dusk, Colors.White) : (LoFi, DarkEdge);
        return (text, Color.Parse(rest.Mid), Color.Parse(rest.Bar), edge);
    }

    /// <summary>A panel inside the space given. Its frame has a hard shadow, unless it lies flat against the screen's edge.</summary>
    public static void DrawPanel(DrawingContext context, Rect space, double opacity, bool framed, bool flat = false)
    {
        var panel = flat ? space : new Rect(space.X, space.Y, space.Width - Shadow, space.Height - Shadow);
        if (framed && !flat)
            context.DrawRectangle(new SolidColorBrush(Line), null, panel.Translate(new Vector(Shadow, Shadow)), Corner, Corner);
        var line = framed ? new Pen(new SolidColorBrush(Line), LineWidth) : null;
        context.DrawRectangle(new SolidColorBrush(Page, opacity), line, panel.Deflate(LineWidth / 2), Corner, Corner);
    }
}
