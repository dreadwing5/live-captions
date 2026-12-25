using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LiveCaptions.Speech;

namespace LiveCaptions.UI;

/// <summary>Draws the captions from the bottom up, newest last, with an outline that stays readable on anything.</summary>
internal sealed class CaptionView : Control
{
    public static readonly double[] Backdrops = [0, 0.45, 0.85];
    public static readonly double[] TextSizes = [20, 24, 28, 34, 40, 48];
    private const double HoverBackdrop = 0.55;
    private const double HeaderHeight = 40;
    private const double SideMargin = 24;
    private const double BottomMargin = 14;
    private const int KeepLines = 50;

    private readonly List<string> lines = [];
    private string partial = "";

    public int Backdrop { get; set { field = value; InvalidateVisual(); } }
    public int TextSize { get; set { field = value; InvalidateVisual(); } }
    public bool Hovered { get; set { field = value; InvalidateVisual(); } }
    public string Status { get; set { field = value; InvalidateVisual(); } } = "";

    public void Add(Caption caption)
    {
        partial = caption.IsFinal ? "" : caption.Text;
        if (caption.IsFinal) lines.Add(caption.Text);
        if (lines.Count > KeepLines) lines.RemoveAt(0);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        // NOTE: Something must be drawn everywhere, or the mouse falls through the see-through parts.
        context.FillRectangle(new SolidColorBrush(Colors.Black, 0.004), new Rect(Bounds.Size));
        var opacity = Math.Max(Backdrops[Backdrop], Hovered ? HoverBackdrop : 0);
        if (opacity > 0) Look.DrawPanel(context, new Rect(Bounds.Size).Deflate(2), opacity, Hovered);
        if (Hovered || Status != CaptionService.Listening) DrawStatus(context);
        DrawCaptions(context);
    }

    private void DrawStatus(DrawingContext context)
    {
        var dot = Status == CaptionService.Listening ? Look.Partial : Look.Accent;
        context.DrawEllipse(new SolidColorBrush(dot), new Pen(new SolidColorBrush(Look.Outline), 2), new Point(30, 22), 6, 6);
        DrawOutlined(context, Layout(Status, 18), new Point(44, 11), Look.Text, 3);
    }

    private void DrawCaptions(DrawingContext context)
    {
        var size = TextSizes[TextSize];
        var y = Bounds.Height - BottomMargin;
        var blocks = lines.AsEnumerable().Reverse().Select((t, i) => (t, i == 0 ? Look.Text : Look.Muted));
        if (partial.Length > 0) blocks = blocks.Prepend((partial, Look.Partial));
        foreach (var (text, colour) in blocks)
            foreach (var line in Wrap(text, size, Bounds.Width - 2 * SideMargin).Reverse())
            {
                y -= line.Height;
                if (y < HeaderHeight) return;
                DrawOutlined(context, line, new Point(SideMargin, y), colour, 5);
            }
    }

    private static IEnumerable<FormattedText> Wrap(string text, double size, double width)
    {
        var line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && Layout(longer, size).Width > width)
            {
                yield return Layout(line, size);
                line = word;
            }
            else line = longer;
        }
        if (line.Length > 0) yield return Layout(line, size);
    }

    private static FormattedText Layout(string text, double size) => new(
        text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(Look.Font), size, Brushes.White);

    private static void DrawOutlined(DrawingContext context, FormattedText text, Point at, Color colour, double outline)
    {
        if (text.BuildGeometry(at) is not { } shape) return;
        context.DrawGeometry(null, new Pen(new SolidColorBrush(Look.Outline), outline, lineJoin: PenLineJoin.Round), shape);
        context.DrawGeometry(new SolidColorBrush(colour), null, shape);
    }
}
