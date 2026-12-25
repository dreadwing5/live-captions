using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using LiveCaptions.Audio;
using LiveCaptions.Remote;
using LiveCaptions.Speech;

namespace LiveCaptions.UI;

internal sealed class SettingsWindow : Window
{
    private const string DefaultMicrophone = "Windows default";
    private readonly ComboBox microphone = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly RadioButton here = new() { Content = "This computer", GroupName = "where" };
    private readonly RadioButton there = new() { Content = "Another computer", GroupName = "where" };
    private readonly ComboBox quality = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox words = new();
    private readonly TextBox address = new() { PlaceholderText = "Address, such as 192.168.1.20" };
    private readonly TextBox code = new() { PlaceholderText = "Pairing code shown on that computer" };
    private readonly CheckBox share = new() { Content = "Let another computer use this one" };
    private readonly TextBlock shareDetails = new() { Foreground = new SolidColorBrush(Look.Muted), TextWrapping = TextWrapping.Wrap };

    public SettingsWindow(Settings settings, Action<Settings> save)
    {
        Title = "Live Captions settings";
        Width = 460;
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

        var accept = new Button
        {
            Padding = default,
            Background = Brushes.Transparent,
            BorderThickness = default,
            IsDefault = true,
            HorizontalAlignment = HorizontalAlignment.Right,
            Content = new Plate { Child = new TextBlock
            {
                Text = "SAVE", FontSize = 18, Foreground = new SolidColorBrush(Look.Outline), Margin = new Thickness(34, 7),
            } },
        };
        accept.Click += (_, _) =>
        {
            save(settings with
            {
                Microphone = microphone.SelectedIndex > 0 ? (string)microphone.SelectedItem! : "",
                Quality = (Quality)quality.SelectedIndex,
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
                    header, Row("Microphone", microphone),
                    Row("Transcribe on", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 20, Children = { here, there } }),
                    remote, local, names, share, shareDetails, accept,
                },
            },
        };
    }

    private static Control Docked(Control control)
    {
        DockPanel.SetDock(control, Dock.Right);
        return control;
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

    /// <summary>The cut-corner shape behind its content: a framed dark panel, or a flat two-tone amber button.</summary>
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
            var shape = Look.CutCorners(r, 10);
            context.DrawGeometry(new SolidColorBrush(Look.Amber), null, shape);
            using (context.PushGeometryClip(shape))
                context.FillRectangle(new SolidColorBrush(Look.Outline, 0.16), new Rect(r.X, r.Center.Y, r.Width, r.Height / 2));
            context.DrawGeometry(null, new Pen(new SolidColorBrush(Look.Outline), 2), shape);
        }
    }
}
