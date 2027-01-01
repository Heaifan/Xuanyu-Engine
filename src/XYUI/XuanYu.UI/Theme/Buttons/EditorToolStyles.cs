using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

public static partial class EditorToolStyles
{
    public static void Configure(Button button, string label, string path, string? shortLabel = null, bool toolbar = false, bool iconOnly = false, Control? trailingContent = null)
    {
        ApplyButton(button);
        bool square = toolbar && (iconOnly || path == EditorIconPaths.Close || path == EditorIconPaths.Undo || path == EditorIconPaths.Redo || path == EditorIconPaths.Check);
        if (!button.Classes.Contains("top-command")) button.Classes.Add("top-command");
        button.Width = double.NaN; button.MinWidth = 0;
        button.Height = button.MinHeight = toolbar ? 36 : 28;
        button.MinWidth = toolbar ? 36 : 0;
        if (square) button.Width = 36;
        button.VerticalAlignment = VerticalAlignment.Center;
        button.Padding = new Thickness(square ? 0 : 6, 0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        var icon = EditorIconGlyphs.Create(path, toolbar ? 16 : 14, button.Foreground, 1.3);
        Control glyph = icon;
        if (toolbar)
        {
            // Toolbar commands use a fixed icon slot above their readable text label.
            icon.Width = 16;
            icon.Height = 16;
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            glyph = new Grid { Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center, Children = { icon } };
        }
        var text = new TextBlock { IsVisible = !iconOnly, Text = shortLabel ?? label, FontFamily = EditorFontStyles.Ui,
            FontSize = toolbar ? 11 : EditorFontStyles.Secondary,
            Foreground = button.Foreground, TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        if (toolbar) { text.Height = 14; text.LineHeight = 14; }
        if (toolbar && !iconOnly)
        {
            var content = new Grid
            {
                ColumnDefinitions = trailingContent is null ? new("20") : new("20,Auto"),
                RowDefinitions = new("20,14"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetRow(text, 1);
            Grid.SetColumnSpan(text, trailingContent is null ? 1 : 2);
            content.Children.Add(glyph); content.Children.Add(text);
            if (trailingContent is not null)
            {
                trailingContent.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(trailingContent, 1);
                content.Children.Add(trailingContent);
            }
            button.Content = content;
        }
        else
            button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
                Children = { glyph, text } };
        TrackGlyph(button);
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
    }

    public static void ApplyButton(Button button)
    {
        EditorControlStyles.ApplyButton(button);
        button.Focusable = false;
        button.Resources["ButtonBackgroundDisabled"] = Brushes.Transparent;
        button.Resources["ButtonBorderBrushDisabled"] = Brushes.Transparent;
        button.Resources["ButtonForegroundDisabled"] = EditorButtonPalette.DisabledForeground;
        Paint(button, false);
    }

    public static void Paint(Button button, bool active)
    {
        button.Background = active ? EditorButtonPalette.Selected : EditorButtonPalette.Tool;
        button.Foreground = active ? EditorButtonPalette.SelectedForeground : EditorButtonPalette.Foreground;
        button.BorderBrush = active ? EditorButtonPalette.SelectedForeground : EditorButtonPalette.Border;
        button.Resources["ButtonBackgroundPointerOver"] = active ? EditorButtonPalette.SelectedHover : EditorButtonPalette.Hover;
        button.Resources["ButtonBackgroundPressed"] = active ? EditorButtonPalette.SelectedPressed : EditorButtonPalette.Pressed;
        button.Resources["ButtonForegroundPressed"] = button.Foreground;
        button.Resources["ButtonBorderBrushPressed"] = button.BorderBrush;
        button.Resources["ButtonForegroundPointerOver"] = button.Foreground;
        button.Resources["ButtonBorderBrushPointerOver"] = button.BorderBrush;
    }

}