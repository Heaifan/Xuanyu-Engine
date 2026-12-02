using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

public static class EditorToolStyles
{
    public static void Configure(Button button, string label, string path, string? shortLabel = null)
    {
        button.Classes.Remove("top-command");
        ApplyButton(button);
        button.Classes.Add("top-command");
        button.Width = button.MinWidth = 36;
        button.Height = 34;
        button.Padding = new Thickness(0);
        var icon = new Path { Data = StreamGeometry.Parse(path),
            Width = 12, Height = 12, Stretch = Stretch.Uniform,
            Stroke = button.Foreground, StrokeThickness = 1, Fill = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center, ClipToBounds = true };
        var text = new TextBlock { Text = shortLabel ?? label, FontSize = 8.5,
            Height = 10, LineHeight = 10, TextAlignment = TextAlignment.Center,
            Foreground = button.Foreground, HorizontalAlignment = HorizontalAlignment.Center };
        button.Content = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2,
            Height = 24, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center, Children = { icon, text } };
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
    }

    internal static void ApplyButton(Button button)
    {
        EditorControlStyles.ApplyButton(button);
        button.Focusable = false;
        button.Resources["ButtonBackgroundDisabled"] = Brushes.Transparent;
        button.Resources["ButtonBorderBrushDisabled"] = Brushes.Transparent;
        button.Resources["ButtonForegroundDisabled"] = EditorTheme.TextMuted;
        Paint(button, false);
    }

    public static void Paint(Button button, bool active)
    {
        button.Background = active ? EditorTheme.AccentSoft : EditorTheme.TabIdle;
        button.Foreground = active ? EditorTheme.Accent : EditorTheme.TextMain;
        button.BorderBrush = active ? EditorTheme.Accent : EditorTheme.Border;
        button.Resources["ButtonBackgroundPointerOver"] = active ? EditorTheme.AccentSoft : EditorTheme.Hover;
        button.Resources["ButtonForegroundPointerOver"] = button.Foreground;
        button.Resources["ButtonBorderBrushPointerOver"] = button.BorderBrush;
        if (!button.Classes.Contains("top-command")) return;
        var panel = (StackPanel)button.Content!;
        ((Path)panel.Children[0]).Stroke = button.Foreground;
        ((TextBlock)panel.Children[1]).Foreground = button.Foreground;
    }
}