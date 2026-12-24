using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorCollectionStyles
{
    public static void Install(Application app)
    {
        app.Resources["ListBoxItemBackgroundPointerOver"] = EditorTheme.Hover;
        app.Resources["ListBoxItemBackgroundSelected"] = EditorTheme.AccentSoft;
        app.Resources["ListBoxItemBackgroundSelectedPointerOver"] = EditorTheme.AccentSoft;
        app.Resources["ListBoxItemForegroundSelected"] = EditorTheme.TextMain;
        app.Styles.Add(new Style(s => s.OfType<ListBox>())
        {
            Setters = { new Setter(ListBox.BackgroundProperty, EditorTheme.PanelBg),
                new Setter(ListBox.ForegroundProperty, EditorTheme.TextMain),
                new Setter(ListBox.FontSizeProperty, EditorControlStyles.FontSize) }
        });
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>())
        {
            Setters = { new Setter(ListBoxItem.MinHeightProperty, EditorContainerStyles.TreeRowHeight),
                new Setter(ListBoxItem.PaddingProperty, new Thickness(8, 0)),
                new Setter(ListBoxItem.VerticalContentAlignmentProperty, VerticalAlignment.Center),
                new Setter(ListBoxItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch) }
        });
    }

    internal static void ConfigureAssetCard(Button button)
    {
        button.CornerRadius = EditorControlStyles.RadiusStandard;
        button.BorderThickness = EditorControlStyles.BorderThicknessStandard;
        button.Padding = new Thickness(4);
        button.Margin = new Thickness(2);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        PaintAssetCard(button, false);
    }

    internal static void PaintAssetCard(Button button, bool selected)
    {
        button.Background = selected ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
        button.BorderBrush = selected ? EditorTheme.Accent : EditorTheme.Border;
        button.Resources["ButtonBackgroundPointerOver"] = selected ? EditorTheme.AccentSoft : EditorTheme.Hover;
        button.Resources["ButtonBorderBrushPointerOver"] = button.BorderBrush;
        button.Resources["ButtonBackgroundPressed"] = selected ? EditorTheme.AccentSoft : EditorTheme.Pressed;
        button.Resources["ButtonBorderBrushPressed"] = button.BorderBrush;
    }
}