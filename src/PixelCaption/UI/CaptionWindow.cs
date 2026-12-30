using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using PixelCaption.Audio;
using PixelCaption.Speech;

namespace PixelCaption.UI;

internal sealed class CaptionWindow : Window
{
    private const double EdgeSize = 10, CatNeedsWidth = 620;
    private static readonly int[] TransparencySteps = [100, 50, 10];
    private readonly CaptionView view = new();
    private static readonly TimeSpan ProblemNoticeTime = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SavedNoticeTime = TimeSpan.FromSeconds(15);
    private const double ControlsWidth = 6 * 34 + 14;
    private readonly IconButton record;
    private readonly Recorder recorder;
    private readonly TextBlock savedText = new() { TextTrimming = TextTrimming.PrefixCharacterEllipsis, TextDecorations = TextDecorations.Underline };
    private readonly Border saved;
    private readonly DispatcherTimer savedTimer = new() { Interval = SavedNoticeTime };
    private string savedFolder = "";
    private readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly StackPanel controls;
    private readonly Cat cat = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 40, Look.Shadow),
    };
    private Placement placement;
    private int[] floating = [];
    private PixelRect screenBounds, freeArea;
    private bool reserved;

    public CaptionWindow(Settings settings, Recorder recorder, Action openSettings)
    {
        this.recorder = recorder;
        Title = "Pixel Caption";
        (Width, Height, MinWidth, MinHeight) = (900, 210, 420, 130);
        WindowDecorations = WindowDecorations.None;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        // NOTE: Captions must not take the focus from where the user types.
        (Topmost, ShowActivated) = (true, false);
        X11.MakeUtility(Handle);
        record = new IconButton(Glyph.Record, "Record", StartOrStopRecording);
        clock.Tick += (_, _) => ShowRecording();
        recorder.Failed += () => Dispatcher.UIThread.Post(() => EndRecording("Recording stopped, the disk cannot be written"));
        controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 6, 14, 0),
            IsVisible = false,
            Children =
            {
                record,
                new IconButton(Glyph.Smaller, "Smaller text", () => ChangeTextSize(-1)),
                new IconButton(Glyph.Larger, "Larger text", () => ChangeTextSize(1)),
                new IconButton(Glyph.Backdrop, "Change transparency", ChangeTransparency),
                new IconButton(Glyph.Settings, "Settings", openSettings),
                new IconButton(Glyph.Close, "Close", Close),
            },
        };
        // NOTE: Coloured font smoothing leaves dark fringes on a see-through window.
        TextOptions.SetTextRenderingMode(controls, TextRenderingMode.Antialias);
        saved = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(16, 6, ControlsWidth + 12, 0),
            Padding = new Thickness(10, 3),
            CornerRadius = new CornerRadius(4),
            Cursor = new Cursor(StandardCursorType.Hand),
            IsVisible = false,
            Child = savedText,
        };
        saved.PointerPressed += (_, e) =>
        {
            e.Handled = true;
            OpenFolder(savedFolder);
        };
        savedTimer.Tick += (_, _) => HideSaved();
        Content = new Panel { Children = { view, cat, controls, saved } };
        view.TextSize = Math.Clamp(settings.TextSize, 0, CaptionView.TextSizes.Length - 1);
        SizeChanged += (_, _) => ShowCat();
        Place(settings.Window);
        UseStyle(settings);
        ShowCat();
        placement = settings.Placement;
        Opened += (_, _) =>
        {
            // NOTE: The desktop forgets this when the window hides.
            (Topmost, Topmost) = (false, true);
            if (floating.Length == 0) floating = Rectangle();
            Dock();
        };
        Screens.Changed += (_, _) =>
        {
            if (!reserved || Screens.ScreenFromWindow(this)?.Bounds == screenBounds) return;
            Undock();
            Dock();
        };
        Closing += (_, _) =>
        {
            Undock();
            recorder.Stop();
        };
    }

    public void ShowStatus(string status)
    {
        view.Status = status;
        cat.IsAwake = status == CaptionService.Listening;
    }

    public void Add(Caption caption)
    {
        view.Add(caption);
        ShowCat();
    }

    private void ShowCat() => cat.IsVisible = view.IsEmpty && Width >= CatNeedsWidth;

    public CaptionView View => view;

    private nint Handle => TryGetPlatformHandle()?.Handle ?? 0;

    public Settings Remember(Settings settings) => settings with
    {
        Transparency = view.Transparency,
        TextSize = view.TextSize,
        Window = placement == Placement.Floating ? Rectangle() : floating,
    };

    private int[] Rectangle() => [Position.X, Position.Y, (int)Width, (int)Height];

    public void UseStyle(Settings settings)
    {
        view.CaptionFont = settings.CaptionFont;
        view.Transparency = Math.Clamp(settings.Transparency, 0, 100);
        view.CaptionColour = settings.CaptionColour;
        foreach (var control in controls.Children) control.InvalidateVisual();
    }

    public void MoveTo(Placement target)
    {
        if (target == placement) return;
        if (placement == Placement.Floating) floating = Rectangle();
        Undock();
        placement = target;
        if (target == Placement.Floating) Place(floating);
        Dock();
    }

    public void ShowOrHide()
    {
        if (IsVisible)
        {
            Undock();
            Hide();
        }
        else Show();
        VisibilityChanged?.Invoke();
    }

    public event Action? VisibilityChanged;
    public event Action? RecordingChanged;

    public void StartOrStopRecording()
    {
        if (recorder.IsRecording)
        {
            var folder = recorder.Stop();
            EndRecording("");
            ShowSaved(folder);
            return;
        }
        try
        {
            recorder.Start();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            EndRecording("The recording folder cannot be written");
            return;
        }
        HideSaved();
        clock.Start();
        ShowRecording();
        record.Set(Glyph.Stop, "Stop recording");
        RecordingChanged?.Invoke();
    }

    private void ShowRecording() => view.Notice = $"Recording {recorder.Length:h\\:mm\\:ss}";

    private void EndRecording(string notice)
    {
        clock.Stop();
        view.Notice = notice;
        record.Set(Glyph.Record, "Record");
        RecordingChanged?.Invoke();
        DispatcherTimer.RunOnce(() =>
        {
            if (!recorder.IsRecording) view.Notice = "";
        }, ProblemNoticeTime);
    }

    private void ShowSaved(string folder)
    {
        savedFolder = folder;
        savedText.Text = $"Saved in {folder}";
        savedText.Foreground = new SolidColorBrush(Look.Ink);
        saved.Background = new SolidColorBrush(Look.Page, 0.9);
        ToolTip.SetTip(saved, "Open this folder");
        view.HideStatus = saved.IsVisible = true;
        savedTimer.Start();
    }

    private void HideSaved()
    {
        savedTimer.Stop();
        view.HideStatus = saved.IsVisible = false;
    }

    public static void OpenFolder(string folder)
    {
        if (!Directory.Exists(folder)) return;
        Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true })?.Dispose();
    }

    private void Dock()
    {
        view.Docked = placement != Placement.Floating;
        if (!view.Docked || !IsVisible || (Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } screen) return;
        // NOTE: Once a strip is reserved, the working area no longer includes it.
        if (!reserved) (screenBounds, freeArea, reserved) = (screen.Bounds, screen.WorkingArea, true);
        var height = (int)(view.DockedHeight * screen.Scaling);
        var top = placement == Placement.Top;
        var strip = new PixelRect(freeArea.X, top ? freeArea.Y : freeArea.Bottom - height, freeArea.Width, height);
        X11.ReserveEdge(Handle, strip, Screens.All.Max(s => s.Bounds.Bottom), top);
        (Position, Width, Height) = (strip.Position, strip.Width / screen.Scaling, strip.Height / screen.Scaling);
    }

    private void Undock()
    {
        if (reserved) X11.ReleaseEdge(Handle);
        reserved = false;
    }

    public void SetClickThrough(bool on)
    {
        X11.LetClicksThrough(Handle, on);
        if (on) SetHovered(false);
    }

    private void SetHovered(bool on) => view.Hovered = controls.IsVisible = on;

    private void ChangeTransparency()
    {
        view.Transparency = TransparencySteps.FirstOrDefault(step => step < view.Transparency, TransparencySteps[0]);
    }

    private void ChangeTextSize(int step)
    {
        view.TextSize = Math.Clamp(view.TextSize + step, 0, CaptionView.TextSizes.Length - 1);
        Dock();
    }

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
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || view.Docked) return;
        if (EdgeAt(e.GetPosition(this)) is { } edge) BeginResizeDrag(edge, e);
        else BeginMoveDrag(e);
    }

    private WindowEdge? EdgeAt(Point p)
    {
        if (view.Docked) return null;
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
