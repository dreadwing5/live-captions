using Avalonia;
using Avalonia.Media;

namespace LiveCaptions.UI;

/// <summary>The colours of one theme. Only Space has cut corners, amber brackets and two-tone shading.</summary>
internal sealed record Palette(
    string Background, string Text, string Muted, string Partial, string Outline, string Border, string Accent, string OnAccent)
{
    public bool IsSpace { get; init; }
    public bool IsLight { get; init; }
    public bool IsMaterial { get; init; }
}

/// <summary>The font, colours and shapes of the chosen theme.</summary>
internal static class Look
{
    private const double Corner = 12;

    // NOTE: These are Space Kickers' colours, from its Theme.uss.
    private static readonly Palette Space = new(
        "#0b1020", "#f7faff", "#a8b8d6", "#73abff", "#050814", "#4d73c7", "#f2b03d", "#050814") { IsSpace = true };
    private static readonly Palette Dark = new(
        "#1c1c1e", "#f5f5f7", "#b4b4ba", "#7ab8ff", "#000000", "#48484c", "#7ab8ff", "#0b1a2b");
    private static readonly Palette Light = new(
        "#ffffff", "#16181d", "#50565f", "#0a56c2", "#ffffff", "#c3c8d0", "#0a56c2", "#ffffff") { IsLight = true };

    // NOTE: These are the baseline dark colours from Google's Material Design.
    private static readonly Palette Material = new(
        "#1e1e1e", "#e6e6e6", "#b0b0b0", "#bb86fc", "#000000", "#3a3a3a", "#bb86fc", "#000000") { IsMaterial = true };

    private static Palette palette = Space;

    private static readonly FontFamily Rajdhani = new("avares://LiveCaptions/Assets/Rajdhani-Medium.ttf#Rajdhani");
    private static readonly FontFamily Roboto = new("avares://Material.Styles/Fonts/Roboto#Roboto");

    public static FontFamily Font => palette.IsMaterial ? Roboto : Rajdhani;

    public static Color Background => Color.Parse(palette.Background);
    public static Color Text => Color.Parse(palette.Text);
    public static Color Muted => Color.Parse(palette.Muted);
    public static Color Partial => Color.Parse(palette.Partial);
    public static Color Outline => Color.Parse(palette.Outline);
    public static Color Accent => Color.Parse(palette.Accent);
    public static Color OnAccent => Color.Parse(palette.OnAccent);
    public static bool IsLight => palette.IsLight;
    public static bool IsMaterial => palette.IsMaterial;
    private static Color Border => Color.Parse(palette.Border);

    public static void Use(ThemeName theme) => palette = theme switch
    {
        ThemeName.Dark => Dark,
        ThemeName.Light => Light,
        ThemeName.Material => Material,
        _ => Space,
    };

    /// <summary>The colours for captions: the theme's, or a chosen colour with an edge it stands out from.</summary>
    public static (Color Text, Color Muted, Color Partial, Color Outline) Captions(CaptionColour colour)
    {
        if (colour == CaptionColour.Theme) return (Text, Muted, Partial, Outline);
        var rest = colour == CaptionColour.Black ? Light : Dark;
        var text = colour switch
        {
            CaptionColour.White => Colors.White,
            CaptionColour.Yellow => Color.Parse("#ffe14d"),
            CaptionColour.Green => Color.Parse("#6dff8a"),
            CaptionColour.Cyan => Color.Parse("#5ef0ff"),
            _ => Colors.Black,
        };
        return (text, Color.Parse(rest.Muted), Color.Parse(rest.Partial), Color.Parse(rest.Outline));
    }

    public static void DrawPanel(DrawingContext context, Rect r, double opacity, bool framed)
    {
        const double cut = 16, bracket = 34;
        var fill = new SolidColorBrush(Background, opacity);
        var border = framed ? new Pen(new SolidColorBrush(Border), 1.5) : null;
        if (!palette.IsSpace)
        {
            context.DrawRectangle(fill, border, r, Corner, Corner);
            return;
        }
        context.DrawGeometry(fill, border, CutCorners(r, cut));
        if (!framed) return;
        var amber = new Pen(new SolidColorBrush(Accent), 3);
        context.DrawGeometry(null, amber, Shape(false, new(r.Left, r.Top + bracket), new(r.Left, r.Top + cut),
            new(r.Left + cut, r.Top), new(r.Left + bracket, r.Top)));
        context.DrawGeometry(null, amber, Shape(false, new(r.Right, r.Bottom - bracket), new(r.Right, r.Bottom - cut),
            new(r.Right - cut, r.Bottom), new(r.Right - bracket, r.Bottom)));
    }

    public static void DrawButton(DrawingContext context, Rect r)
    {
        const double cut = 10, shade = 0.16;
        var fill = new SolidColorBrush(Accent);
        if (!palette.IsSpace)
        {
            context.DrawRectangle(fill, null, r, Corner / 2, Corner / 2);
            return;
        }
        var shape = CutCorners(r, cut);
        context.DrawGeometry(fill, null, shape);
        using (context.PushGeometryClip(shape))
            context.FillRectangle(new SolidColorBrush(Outline, shade), new Rect(r.X, r.Center.Y, r.Width, r.Height / 2));
        context.DrawGeometry(null, new Pen(new SolidColorBrush(Outline), 2), shape);
    }

    /// <summary>A rectangle with its top-left and bottom-right corners cut.</summary>
    private static Geometry CutCorners(Rect r, double cut) => Shape(true,
        new(r.Left + cut, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom - cut),
        new(r.Right - cut, r.Bottom), new(r.Left, r.Bottom), new(r.Left, r.Top + cut));

    private static Geometry Shape(bool closed, params Point[] points) => new PolylineGeometry(points, closed);
}
