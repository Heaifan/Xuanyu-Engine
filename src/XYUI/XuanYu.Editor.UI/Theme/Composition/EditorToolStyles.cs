using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

public static class EditorToolStyles
{
    public static void Configure(Button button, string label, string path, string? shortLabel = null, bool toolbar = false)
    {
        button.Classes.Remove("top-command");
        ApplyButton(button);
        button.Classes.Add("top-command");
        button.Width = double.NaN; button.MinWidth = 0;
        button.Height = button.MinHeight = toolbar ? 30 : 28;
        button.Padding = new Thickness(6, 0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        var geometry = StreamGeometry.Parse(path);
        var icon = new Path { Data = geometry,
            Width = toolbar ? 18 : 16, Height = toolbar ? 18 : 16, Stretch = Stretch.Uniform,
            Stroke = button.Foreground, StrokeThickness = toolbar ? 1.5 : 1.3, Fill = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        Control glyph = icon;
        if (toolbar)
        {
            // Legacy command paths use a 16-unit coordinate system. Keep a fixed optical scale.
            icon.Width = geometry.Bounds.Width * 0.9375 + 1.5;
            icon.Height = geometry.Bounds.Height * 0.9375 + 1.5;
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.StrokeLineCap = PenLineCap.Round; icon.StrokeJoin = PenLineJoin.Round;
            glyph = new Grid { Width = 18, Height = 18, VerticalAlignment = VerticalAlignment.Center, Children = { icon } };
        }
        var text = new TextBlock { Text = shortLabel ?? label, FontSize = 12,
            Foreground = button.Foreground, VerticalAlignment = VerticalAlignment.Center };
        button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center, Children = { glyph, text } };
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
    }

    internal static void ApplyButton(Button button)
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
        if (!button.Classes.Contains("top-command")) return;
        var panel = (StackPanel)button.Content!;
        var glyph = panel.Children[0];
        var icon = glyph is Grid frame ? (Path)frame.Children[0] : (Path)glyph;
        icon.Stroke = button.Foreground;
        ((TextBlock)panel.Children[1]).Foreground = button.Foreground;
    }
}