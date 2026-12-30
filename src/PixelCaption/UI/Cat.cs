using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace PixelCaption.UI;

/// <summary>The cat of Pixel PDF, which keeps the window company until there is something to read. It dozes until the app is listening.</summary>
internal sealed class Cat : Control
{
    private const int Columns = 40, Rows = 22, Scale = 4;
    private const int HeadX = 9, BodyX = 9, BodyY = 13;
    private const int StepsPerBlink = 22, StepsPerBreath = 10, StepsPerEarFlick = 58;
    private static readonly TimeSpan StepTime = TimeSpan.FromMilliseconds(180);

    private static readonly Dictionary<char, IBrush> Ink = new()
    {
        ['k'] = Brush.Parse("#100c1c"), ['d'] = Brush.Parse("#29233d"), ['w'] = Brush.Parse("#f6f1e9"), ['s'] = Brush.Parse("#c9bfd6"),
        ['e'] = Brush.Parse("#ffc94a"), ['g'] = Brush.Parse("#fff6d0"), ['n'] = Brush.Parse("#f58ca0"),
    };

    private static readonly string[] Head =
    [
        "..k...........k..", ".kdk.........kdk.", ".kdnk.......kndk.", ".kdnndkkkkkdnndk.", ".kdddddddddddddk.",
        "kdddddddddddddddk", "kdddddddddddddddk", "kdddddddddddddddk", "kdddddddddddddddk", "kdddddddddddddddk",
        ".kdddddddddddddk.", "..kdddddddddddk..", "...kkdddddddkk...",
    ];

    private static readonly string[] HeadFlick =
        ["..k..............", ".kdk.............", ".kdnk........kkk.", ".kdnndkkkkkddnnk.", .. Head[4..]];

    private static readonly string[] Face = [".....w.....", ".....w.....", "....www....", ".wwwwnwwww.", "wwwwkwkwwww", ".wwwwwwwww.", "...wwwww..."];
    private static readonly string[] EyeOpen = ["gee", "eke", "eke"], EyeClosed = ["...", "s.s", ".s."];

    private static readonly string[] Body =
    [
        "....kdwwwwwdk....", "...kddwwwwwddk...", "..kdddwwwwwdddk..", "..kddddwwwddddk..", ".kdddkdwwwdkdddk.",
        ".kdddkddwddkdddk.", ".kdddkddkddkdddk.", ".kddkwwwkwwwkddk.", "..kkkwwwkwwwkkk..",
    ];

    private static readonly string[] BodyIn =
        ["....kdwwwwwdk....", "..kdddwwwwwdddk..", ".kddddwwwwwddddk.", ".kdddddwwwdddddk.", .. Body[4..]];

    private readonly DispatcherTimer timer = new() { Interval = StepTime };
    private int step;

    public Cat()
    {
        (Width, Height, IsHitTestVisible) = (Columns * Scale, Rows * Scale, false);
        timer.Tick += (_, _) =>
        {
            step++;
            InvalidateVisual();
        };
    }

    public bool IsAwake { get; set { field = value; InvalidateVisual(); } }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty) timer.IsEnabled = IsVisible && TopLevel.GetTopLevel(this) is not null;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        timer.IsEnabled = IsVisible;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        timer.Stop();
    }

    public override void Render(DrawingContext context)
    {
        const int faceX = HeadX + 3, faceY = 6;
        using var _ = context.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased });
        DrawTail(context);
        Draw(context, BodyX, BodyY, step / StepsPerBreath % 2 == 0 ? Body : BodyIn);
        var drop = IsAwake ? 1 : 2;
        Draw(context, HeadX, drop, IsAwake && step % StepsPerEarFlick < 2 ? HeadFlick : Head);
        Draw(context, faceX, drop + faceY - 1, Face);
        var eye = IsAwake && step % StepsPerBlink != 0 ? EyeOpen : EyeClosed;
        Draw(context, faceX, drop + faceY, eye);
        Draw(context, faceX + 8, drop + faceY, eye);
    }

    /// <summary>A curve of thick dots, outline first, with a white tip.</summary>
    private void DrawTail(DrawingContext context)
    {
        const int dots = 40, tip = 33, thick = 3;
        var sway = IsAwake ? Math.Sin(step * 0.35) : 0;
        Point a = new(23, 19), b = new(33, 22), c = new(35 + sway * 2, 14), d = new(31 + sway * 3, 7);
        var path = Enumerable.Range(0, dots).Select(i => At(i / (dots - 1.0))).ToList();
        foreach (var (x, y) in path)
        {
            Fill(context, x - 1, y, thick + 2, thick, Ink['k']);
            Fill(context, x, y - 1, thick, thick + 2, Ink['k']);
        }
        foreach (var (i, (x, y)) in path.Index()) Fill(context, x, y, thick, thick, Ink[i < tip ? 'd' : 'w']);

        (int X, int Y) At(double t)
        {
            var u = 1 - t;
            var at = a * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t);
            return ((int)Math.Round(at.X), (int)Math.Round(at.Y));
        }
    }

    private static void Draw(DrawingContext context, int x, int y, string[] art)
    {
        for (var row = 0; row < art.Length; row++)
            for (var column = 0; column < art[row].Length; column++)
                if (Ink.TryGetValue(art[row][column], out var brush)) Fill(context, x + column, y + row, 1, 1, brush);
    }

    private static void Fill(DrawingContext context, int x, int y, int width, int height, IBrush brush) =>
        context.FillRectangle(brush, new Rect(x * Scale, y * Scale, width * Scale, height * Scale));
}
