using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace PixelCaption.UI;

internal enum Glyph { Record, Stop, Smaller, Larger, Backdrop, Settings, Close, Down, Check }

/// <summary>A picture on a grid of 24 by 24 pixels, in one colour.</summary>
internal sealed class PixelIcon : Control
{
    private const double GridSize = 24;

    // NOTE: Settings, Close, Down and Check are from pixelarticons. The others are drawn to match.
    private static readonly Dictionary<Glyph, Geometry> Shapes = new()
    {
        [Glyph.Record] = Geometry.Parse("M8 3h8v2H8zM8 19h8v2H8zM3 8h2v8H3zM19 8h2v8h-2zM5 5h3v3H5zM16 5h3v3h-3zM5 16h3v3H5zM16 16h3v3h-3zM9 9h6v6H9z"),
        [Glyph.Stop] = Geometry.Parse("M6 6h12v12H6z"),
        [Glyph.Smaller] = Geometry.Parse("M5 6h4v2H5zM3 8h2v10H3zM9 8h2v10H9zM5 12h4v2H5zM14 11h8v2h-8z"),
        [Glyph.Larger] = Geometry.Parse("M5 6h4v2H5zM3 8h2v10H3zM9 8h2v10H9zM5 12h4v2H5zM14 11h8v2h-8zM17 8h2v3h-2zM17 13h2v3h-2z"),
        [Glyph.Backdrop] = Geometry.Parse("M4 4h16v2H4zM4 18h16v2H4zM4 6h2v12H4zM18 6h2v12h-2zM6 12h12v6H6z"),
        [Glyph.Settings] = Geometry.Parse("M3 5h10v2H3V5Zm10-2h4v6h-4V3Zm4 2h4v2h-4V5ZM3 11h2v2H3v-2Zm2-2h4v6H5V9Zm4 2h12v2H9v-2ZM3 17h8v2H3v-2Zm8-2h4v6h-4v-6Zm4 2h6v2h-6v-2Z"),
        [Glyph.Close] = Geometry.Parse("M5 5h2v2H5V5zm4 4H7V7h2v2zm2 2H9V9h2v2zm2 0h-2v2H9v2H7v2H5v2h2v-2h2v-2h2v-2h2v2h2v2h2v2h2v-2h-2v-2h-2v-2h-2v-2zm2-2v2h-2V9h2zm2-2v2h-2V7h2zm0 0V5h2v2h-2z"),
        [Glyph.Down] = Geometry.Parse("M7 8H5v2h2v2h2v2h2v2h2v-2h2v-2h2v-2h2V8h-2v2h-2v2h-2v2h-2v-2H9v-2H7V8z"),
        [Glyph.Check] = Geometry.Parse("M18 6h2v2h-2V6zm-2 4V8h2v2h-2zm-2 2v-2h2v2h-2zm-2 2h2v-2h-2v2zm-2 2h2v-2h-2v2zm-2 0v2h2v-2H8zm-2-2h2v2H6v-2zm0 0H4v-2h2v2z"),
    };

    private readonly Glyph glyph;

    public PixelIcon(Glyph glyph) => (this.glyph, Width, Height, IsHitTestVisible) = (glyph, GridSize, GridSize, false);

    public override void Render(DrawingContext context) => Draw(context, glyph, Bounds.Size, Look.Ink);

    /// <summary>Draws the icon in the middle of the space.</summary>
    public static void Draw(DrawingContext context, Glyph glyph, Size space, Color colour)
    {
        // NOTE: On whole pixels and without smoothing, so that every square stays a square.
        var (left, top) = (Math.Floor((space.Width - GridSize) / 2), Math.Floor((space.Height - GridSize) / 2));
        using (context.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased }))
        using (context.PushTransform(Matrix.CreateTranslation(left, top)))
            context.DrawGeometry(new SolidColorBrush(colour), null, Shapes[glyph]);
    }
}
