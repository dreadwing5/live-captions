using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace PixelCaption.UI;

/// <summary>Gives Avalonia's own controls the sizes, colours and shapes that the Pixel apps share. Made anew when the theme changes.</summary>
internal sealed class PixelStyles : Styles
{
    private const double ControlHeight = 34, MenuLineHeight = 40, MenuLine = 2, HardShadow = 4;
    private const double Rest = 0.10, Hover = 0.15, Pressed = 0.30;
    private static readonly CornerRadius ControlCorner = new(6), MenuCorner = new(4), MenuLineCorner = new(2);

    private readonly IBrush ink = new SolidColorBrush(Look.Ink), mid = new SolidColorBrush(Look.Mid), page = new SolidColorBrush(Look.Page);
    private readonly IBrush line = new SolidColorBrush(Look.Line), chip = new SolidColorBrush(Look.Chip), bar = new SolidColorBrush(Look.Bar);

    public PixelStyles()
    {
        AddColours();
        Add(new Style(x => x.Is<Window>())
        {
            Setters = { new Setter(TemplatedControl.FontSizeProperty, 16.0), new Setter(TemplatedControl.ForegroundProperty, ink) },
        });
        Add(new Style(x => x.OfType<Button>())
        {
            Setters =
            {
                new Setter(Layoutable.MinHeightProperty, ControlHeight), new Setter(TemplatedControl.PaddingProperty, new Thickness(16, 0)),
                new Setter(TemplatedControl.FontWeightProperty, FontWeight.Bold), new Setter(TemplatedControl.CornerRadiusProperty, ControlCorner),
                new Setter(ContentControl.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
                new Setter(ContentControl.VerticalContentAlignmentProperty, VerticalAlignment.Center),
            },
        });
        Add(new Style(x => x.OfType<TextBox>())
        {
            Setters =
            {
                new Setter(Layoutable.MinHeightProperty, ControlHeight), new Setter(TemplatedControl.CornerRadiusProperty, ControlCorner),
                new Setter(TextBox.VerticalContentAlignmentProperty, VerticalAlignment.Center),
            },
        });
        Add(new Style(x => x.OfType<ComboBox>())
        {
            Setters =
            {
                new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<ComboBox>(DropDown)),
                new Setter(TemplatedControl.BackgroundProperty, Raised(Rest)), new Setter(TemplatedControl.ForegroundProperty, ink),
                new Setter(Layoutable.HeightProperty, ControlHeight),
            },
        });
        Add(new Style(x => x.OfType<ComboBox>().Class(":pointerover")) { Setters = { new Setter(TemplatedControl.BackgroundProperty, Raised(Hover)) } });
        Add(new Style(x => x.OfType<ComboBox>().Class(":disabled")) { Setters = { new Setter(Visual.OpacityProperty, 0.5) } });
        Add(new Style(x => x.OfType<ComboBoxItem>())
        {
            Setters =
            {
                new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<ComboBoxItem>(MenuItem)),
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent), new Setter(TemplatedControl.ForegroundProperty, ink),
                new Setter(Layoutable.MinHeightProperty, MenuLineHeight),
            },
        });
        foreach (var state in new[] { ":pointerover", ":focus-visible" })
            Add(new Style(x => x.OfType<ComboBoxItem>().Class(state)) { Setters = { new Setter(TemplatedControl.BackgroundProperty, chip) } });
    }

    private static IBrush Raised(double share) => new SolidColorBrush(Look.Raised(share));

    private void AddColours()
    {
        foreach (var control in new[] { "TextControl", "Button" })
            foreach (var state in new[] { "", "PointerOver", "Pressed", "Focused", "Disabled" })
            {
                Resources[$"{control}Background{state}"] =
                    Raised(control == "TextControl" ? Rest : state == "PointerOver" ? Hover : state == "Pressed" ? Pressed : Rest);
                Resources[$"{control}Foreground{state}"] = state == "Disabled" ? mid : ink;
                Resources[$"{control}BorderBrush{state}"] = state == "Focused" ? bar : Brushes.Transparent;
            }
        foreach (var state in new[] { "", "PointerOver", "Pressed" })
        {
            Resources[$"TextControlPlaceholderForeground{state}"] = mid;
            Resources[$"AccentButtonBackground{state}"] = new SolidColorBrush(Look.Bar, state == "" ? 1 : state == "Pressed" ? 0.8 : 0.9);
            Resources[$"AccentButtonForeground{state}"] = page;
            Resources[$"AccentButtonBorderBrush{state}"] = Brushes.Transparent;
            Resources[$"RadioButtonForeground{state}"] = Resources[$"CheckBoxForegroundUnchecked{state}"] = Resources[$"CheckBoxForegroundChecked{state}"] = ink;
        }
    }

    private Control DropDown(ComboBox box, INameScope names)
    {
        var arrow = new PixelIcon(Glyph.Down) { Margin = new Thickness(0, 0, 8, 0) };
        DockPanel.SetDock(arrow, Dock.Right);
        var chosen = new ContentControl
        {
            Margin = new Thickness(10, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            [!ContentControl.ContentProperty] = box[!ComboBox.SelectionBoxItemProperty],
        };
        var lines = new ItemsPresenter { Name = "PART_ItemsPresenter", [!ItemsPresenter.ItemsPanelProperty] = box[!ItemsControl.ItemsPanelProperty] };
        var menu = new Border
        {
            Background = page,
            BorderBrush = line,
            BorderThickness = new Thickness(MenuLine),
            CornerRadius = MenuCorner,
            Padding = new Thickness(4),
            BoxShadow = new BoxShadows(new BoxShadow { OffsetX = HardShadow, OffsetY = HardShadow, Color = Look.Line }),
            Margin = new Thickness(0, 4, HardShadow, HardShadow),
            Child = new ScrollViewer { Name = "PART_ScrollViewer", Content = lines },
        };
        var popup = new Popup
        {
            Name = "PART_Popup",
            PlacementTarget = box,
            IsLightDismissEnabled = true,
            Child = menu,
            [!Popup.MaxHeightProperty] = box[!ComboBox.MaxDropDownHeightProperty],
            [!!Popup.IsOpenProperty] = box[!!ComboBox.IsDropDownOpenProperty],
        };
        popup.Opened += (_, _) => menu.MinWidth = box.Bounds.Width;
        lines.RegisterInNameScope(names);
        popup.RegisterInNameScope(names);
        return new Panel
        {
            Children =
            {
                new Border
                {
                    CornerRadius = ControlCorner,
                    Child = new DockPanel { Children = { arrow, chosen } },
                    [!Border.BackgroundProperty] = box[!TemplatedControl.BackgroundProperty],
                },
                popup,
            },
        };
    }

    /// <summary>A line of the list. A tick marks the chosen one.</summary>
    private static Control MenuItem(ComboBoxItem item, INameScope _)
    {
        // NOTE: Not a ContentPresenter, which Avalonia's own theme would paint in the accent colour.
        var words = new ContentControl
        {
            VerticalAlignment = VerticalAlignment.Center,
            [!ContentControl.ContentProperty] = item[!ContentControl.ContentProperty],
            [!ContentControl.ContentTemplateProperty] = item[!ContentControl.ContentTemplateProperty],
        };
        var tick = new PixelIcon(Glyph.Check) { [!Visual.IsVisibleProperty] = item[!ListBoxItem.IsSelectedProperty] };
        return new Border
        {
            CornerRadius = MenuLineCorner,
            Padding = new Thickness(8, 0, 12, 0),
            [!Border.BackgroundProperty] = item[!TemplatedControl.BackgroundProperty],
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children = { new Panel { Width = 24, Children = { tick } }, words },
            },
        };
    }
}
