using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using LiveCaptions.Audio;
using LiveCaptions.Remote;
using LiveCaptions.Speech;

namespace LiveCaptions.UI;

internal sealed class SettingsWindow : Window
{
    private const string AppFont = "Same as theme";
    private const string DefaultMicrophone = "Windows default";
    private readonly ComboBox microphone = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly RadioButton here = new() { Content = "This computer", GroupName = "where" };
    private readonly RadioButton there = new() { Content = "Another computer", GroupName = "where" };
    private readonly ComboBox quality = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox theme = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox sound = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox place = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox font = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox colour = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Slider transparency = new() { Minimum = 0, Maximum = 100, TickFrequency = 5, IsSnapToTickEnabled = true };
    private readonly TextBox words = new();
    private readonly TextBox address = new() { PlaceholderText = "Address, such as 192.168.1.20" };
    private readonly TextBox code = new() { PlaceholderText = "Pairing code shown on that computer" };
    private readonly CheckBox share = new() { Content = "Let another computer use this one" };
    private readonly TextBlock shareDetails = new() { Foreground = new SolidColorBrush(Look.Muted), TextWrapping = TextWrapping.Wrap };

    public SettingsWindow(Settings settings, Action<int> previewTransparency, Action<Settings> save)
    {
        Title = "Live Captions settings";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        WindowDecorations = WindowDecorations.None;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var microphones = MicrophoneSource.Names();
        microphone.ItemsSource = microphones.Prepend(DefaultMicrophone).ToList();
        microphone.SelectedIndex = 1 + microphones.ToList().IndexOf(settings.Microphone);
        quality.ItemsSource = Enum.GetValues<Quality>().Select(q => $"{q}  ({SpeechModel.For(q).Megabytes} MB)").ToList();
        quality.SelectedIndex = (int)settings.Quality;
        theme.ItemsSource = Enum.GetValues<ThemeName>();
        theme.SelectedItem = settings.Theme;
        sound.ItemsSource = new[] { "Microphone", "Computer sound", "Both" };
        sound.SelectedIndex = (int)settings.Sound;
        place.ItemsSource = new[] { "Floating", "Top of screen", "Bottom of screen" };
        place.SelectedIndex = (int)settings.Placement;
        var fonts = FontManager.Current.SystemFonts.Select(f => f.Name).Distinct().Order().ToList();
        font.ItemsSource = fonts.Prepend(AppFont).ToList();
        font.SelectedIndex = 1 + fonts.IndexOf(settings.CaptionFont);
        colour.ItemsSource = new[] { "Same as theme", "White", "Yellow", "Green", "Cyan", "Black" };
        colour.SelectedIndex = (int)settings.CaptionColour;
        sound.SelectionChanged += (_, _) => microphone.IsEnabled = sound.SelectedIndex != (int)Sound.Computer;
        microphone.IsEnabled = settings.Sound != Sound.Computer;
        transparency.Value = settings.Transparency;
        var amount = new TextBlock { Text = $"{settings.Transparency}%", Width = 48, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        transparency.ValueChanged += (_, e) =>
        {
            amount.Text = $"{(int)e.NewValue}%";
            previewTransparency((int)e.NewValue);
        };
        // HACK: The Material slider ignores clicks beside its handle, so the value is set here.
        transparency.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.Source is Visual pressed && pressed.FindAncestorOfType<Thumb>(true) is not null) return;
            transparency.Value = 100 * e.GetPosition(transparency).X / transparency.Bounds.Width;
        }, RoutingStrategies.Tunnel);
        words.Text = settings.Words;
        (here.IsChecked, there.IsChecked) = (!settings.UseOtherComputer, settings.UseOtherComputer);
        (address.Text, code.Text, share.IsChecked) = (settings.Address, settings.OtherCode, settings.Share);
        shareDetails.Text = $"Address {LocalAddress()}   Code {settings.ShareCode}";

        var local = Row("Quality", quality);
        var names = Row("Names to get right", words);
        var remote = new StackPanel { Spacing = 8, Children = { address, code } };
        void Refresh()
        {
            var other = there.IsChecked == true;
            remote.IsVisible = other;
            local.IsVisible = names.IsVisible = !other || share.IsChecked == true;
            shareDetails.IsVisible = share.IsChecked == true;
        }
        there.IsCheckedChanged += (_, _) => Refresh();
        share.IsCheckedChanged += (_, _) => Refresh();
        Refresh();

        var accept = Look.IsMaterial ? new Button { Content = "SAVE", IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right } : new Button
        {
            Padding = default,
            Background = Brushes.Transparent,
            BorderThickness = default,
            IsDefault = true,
            HorizontalAlignment = HorizontalAlignment.Right,
            Content = new Plate { Child = new TextBlock
            {
                Text = "SAVE", FontSize = 18, Foreground = new SolidColorBrush(Look.OnAccent), Margin = new Thickness(34, 7),
            } },
        };
        accept.Click += (_, _) =>
        {
            save(settings with
            {
                Microphone = microphone.SelectedIndex > 0 ? (string)microphone.SelectedItem! : "",
                Quality = (Quality)quality.SelectedIndex,
                Transparency = (int)transparency.Value,
                Theme = (ThemeName)theme.SelectedItem!,
                Sound = (Sound)sound.SelectedIndex,
                Placement = (Placement)place.SelectedIndex,
                CaptionFont = font.SelectedIndex > 0 ? (string)font.SelectedItem! : "",
                CaptionColour = (CaptionColour)colour.SelectedIndex,
                Words = words.Text?.Trim() ?? "",
                UseOtherComputer = there.IsChecked == true,
                Address = address.Text?.Trim() ?? "",
                OtherCode = code.Text?.Trim() ?? "",
                Share = share.IsChecked == true,
            });
            Close();
        };
        var header = new DockPanel { Background = Brushes.Transparent, Children = { Docked(new IconButton(Glyph.Close, "Close without saving", Close)), new TextBlock { Text = "Settings", FontSize = 26 } } };
        // NOTE: Only the header moves the window. A drag takes the mouse release that dropdowns open on.
        header.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
        };
        Content = new Plate(framed: true)
        {
            Child = new StackPanel
            {
                Margin = new Thickness(28, 20),
                Spacing = 14,
                Children =
                {
                    header, Pair(Row("Listen to", sound), Row("Microphone", microphone)),
                    Row("Transcribe on", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 20, Children = { here, there } }),
                    remote, local, names, Pair(Row("Theme", theme), Row("Position", place)),
                    Pair(Row("Caption font", font), Row("Caption colour", colour)),
                    Row("Background transparency", new DockPanel { Children = { Docked(amount), transparency } }), share, shareDetails, accept,
                },
            },
        };
    }

    private static Control Docked(Control control)
    {
        DockPanel.SetDock(control, Dock.Right);
        return control;
    }

    private static Grid Pair(Control left, Control right)
    {
        Grid.SetColumn(right, 1);
        return new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 16, Children = { left, right } };
    }

    private static StackPanel Row(string label, Control control) => new()
    {
        Spacing = 4,
        Children = { new TextBlock { Text = label, Foreground = new SolidColorBrush(Look.Muted) }, control },
    };

    private static string LocalAddress() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Count > 0)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString()
        ?? Dns.GetHostName();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close();
    }

    /// <summary>The shape behind its content: a framed panel, or a button.</summary>
    private sealed class Plate(bool framed = false) : Decorator
    {
        public override void Render(DrawingContext context)
        {
            var r = new Rect(Bounds.Size).Deflate(2);
            if (framed)
            {
                Look.DrawPanel(context, r, 0.97, true);
                return;
            }
            Look.DrawButton(context, r);
        }
    }
}
