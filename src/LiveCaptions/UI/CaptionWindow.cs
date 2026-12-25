using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace LiveCaptions.UI;

internal sealed class CaptionWindow : Window
{
    private const double EdgeSize = 10;
    private readonly CaptionView view = new();
    private readonly IconButton eye;
    private readonly StackPanel controls;

    public CaptionWindow(Settings settings, Action openSettings)
    {
        Title = "Live Captions";
        (Width, Height, MinWidth, MinHeight) = (900, 210, 420, 130);
        WindowDecorations = WindowDecorations.None;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        Topmost = true;
        eye = new IconButton(Glyph.Hidden, "", () => SetInRecordings(!InRecordings));
        controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 8, 14, 0),
            IsVisible = false,
            Children =
            {
                new IconButton(Glyph.Smaller, "Smaller text", () => ChangeTextSize(-1)),
                new IconButton(Glyph.Larger, "Larger text", () => ChangeTextSize(1)),
                new IconButton(Glyph.Backdrop, "Change background", () => view.Backdrop = (view.Backdrop + 1) % CaptionView.Backdrops.Length),
                eye,
                new IconButton(Glyph.Settings, "Settings", openSettings),
                new IconButton(Glyph.Close, "Close", Close),
            },
        };
        // NOTE: Coloured font smoothing leaves dark fringes on a see-through window.
        TextOptions.SetTextRenderingMode(controls, TextRenderingMode.Antialias);
        Content = new Panel { Children = { view, controls } };
        view.Backdrop = Math.Clamp(settings.Backdrop, 0, CaptionView.Backdrops.Length - 1);
        view.TextSize = Math.Clamp(settings.TextSize, 0, CaptionView.TextSizes.Length - 1);
        InRecordings = settings.InRecordings;
        Place(settings.Window);
        Opened += (_, _) => SetInRecordings(InRecordings);
    }

    public event Action? RecordingsChanged;

    public CaptionView View => view;
    public bool InRecordings { get; private set; }

    private nint Handle => TryGetPlatformHandle()?.Handle ?? 0;

    public Settings Remember(Settings settings) => settings with
    {
        Backdrop = view.Backdrop,
        TextSize = view.TextSize,
        InRecordings = InRecordings,
        Window = [Position.X, Position.Y, (int)Width, (int)Height],
    };

    public void SetInRecordings(bool on)
    {
        InRecordings = on || !NativeWindow.HideFromRecordings(Handle, true);
        if (on) NativeWindow.HideFromRecordings(Handle, false);
        eye.Set(InRecordings ? Glyph.Shown : Glyph.Hidden, InRecordings ? "Visible in recordings" : "Hidden from recordings");
        RecordingsChanged?.Invoke();
    }

    public void SetClickThrough(bool on)
    {
        NativeWindow.LetClicksThrough(Handle, on);
        if (on) SetHovered(false);
    }

    public void Redraw()
    {
        view.InvalidateVisual();
        foreach (var control in controls.Children) control.InvalidateVisual();
    }

    private void SetHovered(bool on) => view.Hovered = controls.IsVisible = on;

    private void ChangeTextSize(int step) =>
        view.TextSize = Math.Clamp(view.TextSize + step, 0, CaptionView.TextSizes.Length - 1);

    private void Place(int[] saved)
    {
        WindowStartupLocation = WindowStartupLocation.Manual;
        if (saved is [var x, var y, var width, var height]
            && Screens.All.Any(s => s.WorkingArea.Contains(new PixelPoint(x + 40, y + 40))))
        {
            (Position, Width, Height) = (new PixelPoint(x, y), width, height);
            return;
        }
        if (Screens.Primary is not { } screen) return;
        var area = screen.WorkingArea;
        Width = Math.Min(Width, area.Width / screen.Scaling - 40);
        Position = new PixelPoint(area.X + (int)(area.Width - Width * screen.Scaling) / 2,
            area.Bottom - (int)((Height + 30) * screen.Scaling));
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        SetHovered(true);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        SetHovered(false);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Cursor = new Cursor(EdgeAt(e.GetPosition(this)) switch
        {
            WindowEdge.NorthWest or WindowEdge.SouthEast => StandardCursorType.TopLeftCorner,
            WindowEdge.NorthEast or WindowEdge.SouthWest => StandardCursorType.TopRightCorner,
            WindowEdge.West or WindowEdge.East => StandardCursorType.SizeWestEast,
            WindowEdge.North or WindowEdge.South => StandardCursorType.SizeNorthSouth,
            _ => StandardCursorType.Arrow,
        });
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (EdgeAt(e.GetPosition(this)) is { } edge) BeginResizeDrag(edge, e);
        else BeginMoveDrag(e);
    }

    private WindowEdge? EdgeAt(Point p)
    {
        var (left, right) = (p.X < EdgeSize, p.X > Bounds.Width - EdgeSize);
        var (top, bottom) = (p.Y < EdgeSize, p.Y > Bounds.Height - EdgeSize);
        return (left, right, top, bottom) switch
        {
            (true, _, true, _) => WindowEdge.NorthWest,
            (true, _, _, true) => WindowEdge.SouthWest,
            (_, true, true, _) => WindowEdge.NorthEast,
            (_, true, _, true) => WindowEdge.SouthEast,
            (true, _, _, _) => WindowEdge.West,
            (_, true, _, _) => WindowEdge.East,
            (_, _, true, _) => WindowEdge.North,
            (_, _, _, true) => WindowEdge.South,
            _ => null,
        };
    }
}
