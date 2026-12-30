using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace PixelCaption.UI;

internal sealed class App(CaptionService service, string folder, bool alone) : Application
{
    private Settings settings = Settings.Load(folder);
    private SettingsWindow? settingsWindow;

    public override void Initialize()
    {
        UseTheme();
    }

    private void UseTheme()
    {
        Look.Use(settings.Theme);
        var variant = Look.IsLight ? ThemeVariant.Light : ThemeVariant.Dark;
        RequestedThemeVariant = variant;
        UseColours();
        Styles.Clear();
        Styles.Add(new FluentTheme
        {
            Palettes = { [variant] = new ColorPaletteResources { Accent = Look.Bar, RegionColor = Look.Page } },
        });
        Styles.Add(new Style(x => x.Is<Window>()) { Setters = { new Setter(TemplatedControl.FontSizeProperty, 16.0) } });
    }

    /// <summary>Gives Avalonia's own controls the flat, raised look of the Pixel apps.</summary>
    private void UseColours()
    {
        var (chip, line, bar, clear) = (new SolidColorBrush(Look.Chip), new SolidColorBrush(Look.Line), new SolidColorBrush(Look.Bar), Brushes.Transparent);
        foreach (var control in new[] { "ComboBox", "TextControl", "Button" })
            foreach (var state in new[] { "", "PointerOver", "Pressed", "Focused", "Disabled" })
            {
                Resources[$"{control}Background{state}"] = state is "PointerOver" or "Pressed" && control != "TextControl" ? line : chip;
                Resources[$"{control}BorderBrush{state}"] = state == "Focused" ? bar : clear;
            }
        Resources["ComboBoxDropDownBackground"] = new SolidColorBrush(Look.Page);
        Resources["ComboBoxDropDownBorderBrush"] = line;
        Resources["ComboBoxDropdownBorderThickness"] = new Thickness(2);
        (Resources["ControlCornerRadius"], Resources["OverlayCornerRadius"]) = (new CornerRadius(6), new CornerRadius(4));
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;
        desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
        var icon = new WindowIcon(AssetLoader.Open(new Uri("avares://pixel-caption/Assets/icon.png")));
        service.Recorder.SaveIn(settings.RecordingFolder);
        CaptionWindow window = null!;
        window = new CaptionWindow(settings, service.Recorder, () => OpenSettings(window, icon)) { Icon = icon };
        desktop.MainWindow = window;
        AddTray(window, icon, desktop);

        service.StatusChanged += text => Dispatcher.UIThread.Post(() => window.ShowStatus(text));
        service.Captioned += caption => Dispatcher.UIThread.Post(() => window.Add(caption));
        service.TestFileEnded += () => Dispatcher.UIThread.Post(() => desktop.Shutdown());
        window.Closing += (_, _) =>
        {
            settings = window.Remember(settings);
            settings.Save(folder);
        };
        desktop.Exit += (_, _) => Task.Run(service.StopAsync).Wait(TimeSpan.FromSeconds(5));
        if (alone) _ = RunningApp.ListenAsync(wish => Dispatcher.UIThread.Post(() =>
        {
            if (wish == RunningApp.ShowOrHide || !window.IsVisible) window.ShowOrHide();
        }));
        _ = service.RestartAsync(settings);
        base.OnFrameworkInitializationCompleted();
    }

    private void OpenSettings(CaptionWindow window, WindowIcon icon)
    {
        if (settingsWindow is not null)
        {
            settingsWindow.TakeFocus();
            return;
        }
        // NOTE: The caption window's own buttons also change settings, so take those in before showing them.
        settings = window.Remember(settings);
        settingsWindow = new SettingsWindow(settings, service.Recorder.DefaultFolder, percent => window.View.Transparency = percent, changed =>
        {
            var sameListening = changed.ListensLike(settings);
            settings = changed;
            settings.Save(folder);
            service.Recorder.SaveIn(settings.RecordingFolder);
            UseTheme();
            window.UseStyle(settings);
            window.MoveTo(settings.Placement);
            if (!sameListening) _ = service.RestartAsync(settings);
        })
        {
            Icon = icon,
            // NOTE: It asks for the focus by itself, because GNOME would answer Avalonia's request with an "is ready" notification.
            ShowActivated = false,
        };
        settingsWindow.Closed += (_, _) =>
        {
            settingsWindow = null;
            window.View.Transparency = settings.Transparency;
        };
        settingsWindow.Show();
        settingsWindow.TakeFocus();
    }

    private void AddTray(CaptionWindow window, WindowIcon icon, IClassicDesktopStyleApplicationLifetime desktop)
    {
        var record = new NativeMenuItem("Record") { ToggleType = MenuItemToggleType.CheckBox };
        record.Click += (_, _) => window.StartOrStopRecording();
        window.RecordingChanged += () => record.IsChecked = service.Recorder.IsRecording;
        var files = new NativeMenuItem("Open recordings");
        files.Click += (_, _) =>
        {
            Directory.CreateDirectory(service.Recorder.Folder);
            CaptionWindow.OpenFolder(service.Recorder.Folder);
        };
        var show = new NativeMenuItem("Show captions") { ToggleType = MenuItemToggleType.CheckBox, IsChecked = true };
        show.Click += (_, _) => window.ShowOrHide();
        window.VisibilityChanged += () => show.IsChecked = window.IsVisible;
        var clicks = new NativeMenuItem("Let clicks pass through") { ToggleType = MenuItemToggleType.CheckBox };
        clicks.Click += (_, _) => window.SetClickThrough(clicks.IsChecked = !clicks.IsChecked);
        var open = new NativeMenuItem("Settings");
        open.Click += (_, _) => OpenSettings(window, icon);
        var quit = new NativeMenuItem("Quit");
        quit.Click += (_, _) => window.Close();
        TrayIcon.SetIcons(this, [new TrayIcon
        {
            Icon = icon,
            ToolTipText = "Pixel Caption",
            Menu = new NativeMenu { Items = { record, files, new NativeMenuItemSeparator(), show, clicks, open, new NativeMenuItemSeparator(), quit } },
        }]);
        desktop.Exit += (_, _) => TrayIcon.SetIcons(this, null);
    }
}
