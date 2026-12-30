using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using PixelCaption.Speech;

namespace PixelCaption.UI;

/// <summary>Draws the captions from the bottom up, newest last, with an outline that stays readable on anything.</summary>
internal sealed class CaptionView : Control
{
    public static readonly double[] TextSizes = [20, 24, 28, 34, 40, 48];
    private const double HoverBackdrop = 0.88;

    /// <summary>From here on the background counts as a panel that the words belong to.</summary>
    private const double PanelOpacity = 0.5;

    private const double HeaderHeight = 44;
    private const double SideMargin = 24;
    private const double BottomMargin = 18;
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
    public bool IsEmpty => lines.Count == 0 && partial.Length == 0;

    private FontFamily Font => CaptionFont.Length == 0 ? FontFamily.Default : new FontFamily(CaptionFont);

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
        if (opacity > 0) Look.DrawPanel(context, new Rect(Bounds.Size), opacity, Hovered || IsEmpty, Docked);
        if (!HideStatus && (Hovered || IsEmpty || Notice.Length > 0 || Status != CaptionService.Listening)) DrawStatus(context, opacity >= PanelOpacity);
        DrawCaptions(context, opacity >= PanelOpacity);
    }

    private void DrawStatus(DrawingContext context, bool onPanel)
    {
        var working = Status == CaptionService.Listening;
        var text = Notice.Length == 0 ? Status : working ? Notice : $"{Notice}   {Status}";
        const double dot = 10, textSize = 15;
        var (ink, calm, active, edge) = Look.Words(CaptionColour.Theme, onPanel);
        context.FillRectangle(new SolidColorBrush(working && Notice.Length == 0 ? calm : active), new Rect(SideMargin, 17, dot, dot));
        DrawOutlined(context, Layout(text, textSize, FontFamily.Default), new Point(SideMargin + 2 * dot, 11), ink, edge, 3);
    }

    private void DrawCaptions(DrawingContext context, bool onPanel)
    {
        var size = TextSizes[TextSize];
        var y = Bounds.Height - BottomMargin;
        var (current, older, unfinished, outline) = Look.Words(CaptionColour, onPanel);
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
        text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(font, weight: FontWeight.Medium), size, Brushes.White);

    private static void DrawOutlined(DrawingContext context, FormattedText text, Point at, Color colour, Color edge, double width)
    {
        if (text.BuildGeometry(at) is not { } shape) return;
        context.DrawGeometry(null, new Pen(new SolidColorBrush(edge), width, lineJoin: PenLineJoin.Round), shape);
        context.DrawGeometry(new SolidColorBrush(colour), null, shape);
    }
}
