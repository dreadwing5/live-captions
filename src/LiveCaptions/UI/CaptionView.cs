using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LiveCaptions.Speech;

namespace LiveCaptions.UI;

/// <summary>Draws the captions from the bottom up, newest last, with an outline that stays readable on anything.</summary>
internal sealed class CaptionView : Control
{
    public static readonly double[] TextSizes = [20, 24, 28, 34, 40, 48];
    private const double HoverBackdrop = 0.55;
    private const double HeaderHeight = 40;
    private const double SideMargin = 24;
    private const double BottomMargin = 14;
    private const string Hint = "Captions will appear here";
    private const int KeepLines = 50;
    private const int DockedLines = 3;
    private const double LineSpacing = 1.4;

    private readonly List<string> lines = [];
    private string partial = "";

    /// <summary>In percent. The panel is kept solid enough for the controls while the mouse is over it.</summary>
    public int Transparency { get; set { field = value; InvalidateVisual(); } }
    public int TextSize { get; set { field = value; InvalidateVisual(); } }
    public bool Docked { get; set { field = value; InvalidateVisual(); } }
    public string CaptionFont { get; set { field = value; InvalidateVisual(); } } = "";
    public CaptionColour CaptionColour { get; set { field = value; InvalidateVisual(); } }
    public bool Hovered { get; set { field = value; InvalidateVisual(); } }
    public string Status { get; set { field = value; InvalidateVisual(); } } = "";

    /// <summary>Tall enough for a few lines at the current text size.</summary>
    public double DockedHeight => HeaderHeight + BottomMargin + DockedLines * LineSpacing * TextSizes[TextSize];

    // NOTE: A see-through window without words cannot be found, so it shows itself until the first caption.
    private bool IsEmpty => lines.Count == 0 && partial.Length == 0;

    private FontFamily Font => CaptionFont.Length == 0 ? Look.Font : new FontFamily(CaptionFont);

    /// <summary>Shown whenever it is set, even when the mouse is away.</summary>
    public string Notice { get; set { field = value; InvalidateVisual(); } } = "";

    /// <summary>Leaves the status line free for something else.</summary>
    public bool HideStatus { get; set { field = value; InvalidateVisual(); } }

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
        var opacity = Math.Max(1 - Transparency / 100.0, Hovered || IsEmpty ? HoverBackdrop : 0);
        if (opacity > 0) Look.DrawPanel(context, new Rect(Bounds.Size).Deflate(2), opacity, Hovered || IsEmpty);
        if (!HideStatus && (Hovered || IsEmpty || Notice.Length > 0 || Status != CaptionService.Listening)) DrawStatus(context);
        DrawCaptions(context);
    }

    private void DrawStatus(DrawingContext context)
    {
        var working = Status == CaptionService.Listening;
        var dot = working && Notice.Length == 0 ? Look.Partial : Look.Accent;
        var text = Notice.Length == 0 ? Status : working ? Notice : $"{Notice}   {Status}";
        context.DrawEllipse(new SolidColorBrush(dot), new Pen(new SolidColorBrush(Look.Outline), 2), new Point(30, 22), 6, 6);
        DrawOutlined(context, Layout(text, 18, Look.Font), new Point(44, 11), Look.Text, Look.Outline, 3);
    }

    private void DrawCaptions(DrawingContext context)
    {
        var size = TextSizes[TextSize];
        var y = Bounds.Height - BottomMargin;
        var (current, older, unfinished, outline) = Look.Captions(CaptionColour);
        var blocks = lines.AsEnumerable().Reverse().Select((t, i) => (t, i == 0 ? current : older));
        if (IsEmpty) blocks = [(Hint, older)];
        if (partial.Length > 0) blocks = blocks.Prepend((partial, unfinished));
        foreach (var (text, colour) in blocks)
            foreach (var line in Wrap(text, size, Font, Bounds.Width - 2 * SideMargin).Reverse())
            {
                y -= line.Height;
                if (y < HeaderHeight) return;
                DrawOutlined(context, line, new Point(SideMargin, y), colour, outline, 5);
            }
    }

    private static IEnumerable<FormattedText> Wrap(string text, double size, FontFamily font, double width)
    {
        var line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && Layout(longer, size, font).Width > width)
            {
                yield return Layout(line, size, font);
                line = word;
            }
            else line = longer;
        }
        if (line.Length > 0) yield return Layout(line, size, font);
    }

    private static FormattedText Layout(string text, double size, FontFamily font) => new(
        text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(font), size, Brushes.White);

    private static void DrawOutlined(DrawingContext context, FormattedText text, Point at, Color colour, Color edge, double width)
    {
        if (text.BuildGeometry(at) is not { } shape) return;
        context.DrawGeometry(null, new Pen(new SolidColorBrush(edge), width, lineJoin: PenLineJoin.Round), shape);
        context.DrawGeometry(new SolidColorBrush(colour), null, shape);
    }
}
