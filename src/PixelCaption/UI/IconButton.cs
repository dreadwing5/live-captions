using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace PixelCaption.UI;

/// <summary>A pixel icon. The tip is also its name for screen readers.</summary>
internal sealed class IconButton : Button
{
    private Glyph glyph;

    public IconButton(Glyph glyph, string tip, Action action)
    {
        (Width, Height, Cursor) = (34, 32, new Cursor(StandardCursorType.Hand));
        Click += (_, _) => action();
        Set(glyph, tip);
    }

    protected override Type StyleKeyOverride => typeof(IconButton);

    public void Set(Glyph newGlyph, string tip)
    {
        glyph = newGlyph;
        ToolTip.SetTip(this, tip);
        AutomationProperties.SetName(this, tip);
        InvalidateVisual();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsPointerOverProperty || change.Property == IsFocusedProperty) InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        const double corner = 9;
        var active = IsPointerOver || IsFocused;
        context.DrawRectangle(active ? new SolidColorBrush(Look.Chip) : Brushes.Transparent, null, new Rect(Bounds.Size), corner, corner);
        PixelIcon.Draw(context, glyph, Bounds.Size, active || glyph == Glyph.Stop ? Look.Bar : Look.Ink);
    }
}
