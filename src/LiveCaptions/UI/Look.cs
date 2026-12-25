using Avalonia;
using Avalonia.Media;

namespace LiveCaptions.UI;

/// <summary>Colours, font and shapes shared with Space Kickers (its Theme.uss).</summary>
internal static class Look
{
    public static readonly Color Background = Color.Parse("#0b1020");
    public static readonly Color Amber = Color.Parse("#f2b03d");
    public static readonly Color Blue = Color.Parse("#73abff");
    public static readonly Color Muted = Color.Parse("#a8b8d6");
    public static readonly Color Text = Color.Parse("#f7faff");
    public static readonly Color Outline = Color.Parse("#050814");
    public static readonly Color Border = Color.Parse("#4d73c7");
    public static readonly FontFamily Font = new("avares://LiveCaptions/Assets/Rajdhani-Medium.ttf#Rajdhani");

    /// <summary>A rectangle with its top-left and bottom-right corners cut.</summary>
    public static Geometry CutCorners(Rect r, double cut) => Shape(true,
        new(r.Left + cut, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom - cut),
        new(r.Right - cut, r.Bottom), new(r.Left, r.Bottom), new(r.Left, r.Top + cut));

    public static Geometry Shape(bool closed, params Point[] points) => new PolylineGeometry(points, closed);

    public static void DrawPanel(DrawingContext context, Rect r, double opacity, bool framed)
    {
        const double cut = 16, bracket = 34;
        context.DrawGeometry(new SolidColorBrush(Background, opacity), null, CutCorners(r, cut));
        if (!framed) return;
        context.DrawGeometry(null, new Pen(new SolidColorBrush(Border), 1.5), CutCorners(r, cut));
        var amber = new Pen(new SolidColorBrush(Amber), 3);
        context.DrawGeometry(null, amber, Shape(false, new(r.Left, r.Top + bracket), new(r.Left, r.Top + cut),
            new(r.Left + cut, r.Top), new(r.Left + bracket, r.Top)));
        context.DrawGeometry(null, amber, Shape(false, new(r.Right, r.Bottom - bracket), new(r.Right, r.Bottom - cut),
            new(r.Right - cut, r.Bottom), new(r.Right - bracket, r.Bottom)));
    }
}
