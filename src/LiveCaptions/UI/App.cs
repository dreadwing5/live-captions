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
        RequestedThemeVariant = ThemeVariant.Dark;
        Styles.Add(new FluentTheme
        {
            Palettes = { [ThemeVariant.Dark] = new ColorPaletteResources { Accent = Look.Amber, RegionColor = Look.Background } },
        });
        Styles.Add(new Style(x => x.Is<Window>())
        {
            Setters = { new Setter(Window.FontFamilyProperty, Look.Font), new Setter(Window.FontSizeProperty, 17.0) },
        });
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;
        desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
        var icon = new WindowIcon(AssetLoader.Open(new Uri("avares://LiveCaptions/Assets/icon.ico")));
        var window = new CaptionWindow(settings, () => OpenSettings(icon)) { Icon = icon };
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

    private void OpenSettings(WindowIcon icon)
    {
        if (settingsWindow is not null)
        {
            settingsWindow.Activate();
            return;
        }
        settingsWindow = new SettingsWindow(settings, changed =>
        {
            settings = changed;
            settings.Save(folder);
            _ = service.RestartAsync(settings);
        }) { Icon = icon };
        settingsWindow.Closed += (_, _) => settingsWindow = null;
        settingsWindow.Show();
    }

    private void AddTray(CaptionWindow window, WindowIcon icon, IClassicDesktopStyleApplicationLifetime desktop)
    {
        var recordings = new NativeMenuItem("Show in recordings") { ToggleType = MenuItemToggleType.CheckBox };
        recordings.Click += (_, _) => window.SetInRecordings(!window.InRecordings);
        window.RecordingsChanged += () => recordings.IsChecked = window.InRecordings;
        var clicks = new NativeMenuItem("Let clicks pass through") { ToggleType = MenuItemToggleType.CheckBox };
        clicks.Click += (_, _) => window.SetClickThrough(clicks.IsChecked = !clicks.IsChecked);
        var open = new NativeMenuItem("Settings");
        open.Click += (_, _) => OpenSettings(icon);
        var quit = new NativeMenuItem("Quit");
        quit.Click += (_, _) => window.Close();
        TrayIcon.SetIcons(this, [new TrayIcon
        {
            Icon = icon,
            ToolTipText = "Live Captions",
            Menu = new NativeMenu { Items = { recordings, clicks, open, new NativeMenuItemSeparator(), quit } },
        }]);
        desktop.Exit += (_, _) => TrayIcon.SetIcons(this, null);
    }
}
