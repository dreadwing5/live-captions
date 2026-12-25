using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace LiveCaptions.UI;

internal sealed class App(CaptionService service, string folder) : Application
{
    private Settings settings = Settings.Load(folder);
    private SettingsWindow? settingsWindow;

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        UseTheme();
        Styles.Add(new Style(x => x.Is<Window>())
        {
            Setters = { new Setter(Window.FontFamilyProperty, Look.Font), new Setter(Window.FontSizeProperty, 17.0) },
        });
    }

    private void UseTheme()
    {
        Look.Use(settings.Theme);
        var variant = Look.IsLight ? ThemeVariant.Light : ThemeVariant.Dark;
        RequestedThemeVariant = variant;
        Styles[0] = new FluentTheme
        {
            Palettes = { [variant] = new ColorPaletteResources { Accent = Look.Accent, RegionColor = Look.Background } },
        };
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;
        desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
        var icon = new WindowIcon(AssetLoader.Open(new Uri("avares://LiveCaptions/Assets/icon.ico")));
        CaptionWindow window = null!;
        window = new CaptionWindow(settings, service.Recorder, () => OpenSettings(window, icon)) { Icon = icon };
        desktop.MainWindow = window;
        AddTray(window, icon, desktop);

        service.StatusChanged += text => Dispatcher.UIThread.Post(() => window.View.Status = text);
        service.Captioned += caption => Dispatcher.UIThread.Post(() => window.View.Add(caption));
        service.TestFileEnded += () => Dispatcher.UIThread.Post(() => desktop.Shutdown());
        window.Closing += (_, _) =>
        {
            settings = window.Remember(settings);
            settings.Save(folder);
        };
        desktop.Exit += (_, _) => Task.Run(service.StopAsync).Wait(TimeSpan.FromSeconds(5));
        _ = service.RestartAsync(settings);
        base.OnFrameworkInitializationCompleted();
    }

    private void OpenSettings(CaptionWindow window, WindowIcon icon)
    {
        if (settingsWindow is not null)
        {
            settingsWindow.Activate();
            return;
        }
        settingsWindow = new SettingsWindow(settings, changed =>
        {
            var sameListening = changed.ListensLike(settings);
            settings = changed;
            settings.Save(folder);
            UseTheme();
            window.UseStyle(settings);
            window.MoveTo(settings.Placement);
            if (!sameListening) _ = service.RestartAsync(settings);
        }) { Icon = icon };
        settingsWindow.Closed += (_, _) => settingsWindow = null;
        settingsWindow.Show();
    }

    private void AddTray(CaptionWindow window, WindowIcon icon, IClassicDesktopStyleApplicationLifetime desktop)
    {
        var recordings = new NativeMenuItem("Show in recordings") { ToggleType = MenuItemToggleType.CheckBox };
        recordings.Click += (_, _) => window.SetInRecordings(!window.InRecordings);
        window.RecordingsChanged += () => recordings.IsChecked = window.InRecordings;
        var record = new NativeMenuItem("Record") { ToggleType = MenuItemToggleType.CheckBox };
        record.Click += (_, _) => window.StartOrStopRecording();
        window.RecordingChanged += () => record.IsChecked = service.Recorder.IsRecording;
        var files = new NativeMenuItem("Open recordings");
        files.Click += (_, _) =>
        {
            Directory.CreateDirectory(service.Recorder.Folder);
            Process.Start(new ProcessStartInfo(service.Recorder.Folder) { UseShellExecute = true })?.Dispose();
        };
        var show = new NativeMenuItem("Show captions (Ctrl+Alt+F10)") { ToggleType = MenuItemToggleType.CheckBox, IsChecked = true };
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
            ToolTipText = "Live Captions",
            Menu = new NativeMenu { Items = { record, files, new NativeMenuItemSeparator(), show, recordings, clicks, open, new NativeMenuItemSeparator(), quit } },
        }]);
        desktop.Exit += (_, _) => TrayIcon.SetIcons(this, null);
    }
}
