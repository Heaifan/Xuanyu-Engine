using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

public static partial class EditorToolStyles
{
    public static void Configure(Button button, string label, string path, string? shortLabel = null, bool toolbar = false, bool iconOnly = false)
    {
        ApplyButton(button);
        if (!button.Classes.Contains("top-command")) button.Classes.Add("top-command");
        button.Width = double.NaN; button.MinWidth = 0;
        button.Height = button.MinHeight = toolbar ? 36 : 28;
        button.MinWidth = toolbar ? 44 : 0;
        button.Padding = toolbar ? new Thickness(2, 1) : new Thickness(6, 0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        var geometry = StreamGeometry.Parse(path);
        var icon = new Path { Data = geometry,
            Width = toolbar ? 20 : 16, Height = toolbar ? 20 : 16, Stretch = Stretch.Uniform,
            Stroke = button.Foreground, StrokeThickness = toolbar ? 1.5 : 1.3, Fill = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        Control glyph = icon;
        if (toolbar)
        {
            // Toolbar commands use a fixed icon slot above their readable text label.
            icon.Width = 14;
            icon.Height = 14;
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.StrokeLineCap = PenLineCap.Round; icon.StrokeJoin = PenLineJoin.Round;
            glyph = new Grid { Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center, Children = { icon } };
        }
        var text = new TextBlock { IsVisible = !iconOnly, Text = shortLabel ?? label, FontFamily = EditorFontStyles.Ui,
            FontSize = toolbar ? 11 : EditorFontStyles.Secondary,
            Foreground = button.Foreground, TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        button.Content = new StackPanel { Orientation = toolbar ? Orientation.Vertical : Orientation.Horizontal,
            Spacing = toolbar ? 0 : 4, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center, Children = { glyph, text } };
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