using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace LiveCaptions.UI;

internal enum Glyph { Record, Stop, Smaller, Larger, Backdrop, Hidden, Shown, Settings, Close }

/// <summary>A flat icon drawn in code. The tip is also its name for screen readers.</summary>
internal sealed class IconButton : Button
{
    private Glyph glyph;

    public IconButton(Glyph glyph, string tip, Action action)
    {
        (Width, Height, Cursor) = (32, 28, new Cursor(StandardCursorType.Hand));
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
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var brush = new SolidColorBrush(IsPointerOver || IsFocused ? Look.Accent : Look.Text);
        var pen = new Pen(brush, 2, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        var c = new Point(Bounds.Width / 2, Bounds.Height / 2);
        switch (glyph)
        {
            case Glyph.Record:
                context.DrawEllipse(null, pen, c, 8, 8);
                context.DrawEllipse(brush, null, c, 4, 4);
                break;
            case Glyph.Stop:
                context.DrawRectangle(brush, null, new Rect(c.X - 6, c.Y - 6, 12, 12), 2, 2);
                break;
            case Glyph.Smaller or Glyph.Larger:
                var letter = new FormattedText("A", System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, new Typeface(Look.Font), glyph == Glyph.Smaller ? 16 : 25, brush);
                context.DrawText(letter, new Point(c.X - letter.Width / 2, c.Y - letter.Height / 2));
                break;
            case Glyph.Backdrop:
                context.DrawRectangle(null, pen, new Rect(c.X - 8, c.Y - 6, 16, 12));
                context.FillRectangle(brush, new Rect(c.X - 8, c.Y, 16, 6));
                break;
            case Glyph.Hidden or Glyph.Shown:
                context.DrawGeometry(null, pen, StreamGeometry.Parse(
                    FormattableString.Invariant($"M{c.X - 9},{c.Y} Q{c.X},{c.Y - 11} {c.X + 9},{c.Y} Q{c.X},{c.Y + 11} {c.X - 9},{c.Y}Z")));
                context.DrawEllipse(brush, null, c, 2.5, 2.5);
                if (glyph == Glyph.Hidden) context.DrawLine(pen, c + new Point(-8, 8), c + new Point(8, -8));
                break;
            case Glyph.Settings:
                foreach (var (y, knob) in new[] { (-5.0, 3.0), (0.0, -4.0), (5.0, 1.0) })
                {
                    context.DrawLine(pen, c + new Point(-8, y), c + new Point(8, y));
                    context.DrawEllipse(brush, null, c + new Point(knob, y), 2.5, 2.5);
                }
                break;
            case Glyph.Close:
                context.DrawLine(pen, c + new Point(-5, -5), c + new Point(5, 5));
                context.DrawLine(pen, c + new Point(-5, 5), c + new Point(5, -5));
                break;
        }
    }
}
