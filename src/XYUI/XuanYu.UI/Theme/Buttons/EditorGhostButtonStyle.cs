using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

public static class EditorGhostButtonStyle
{
    public static void Apply(Button button)
    {
        if (button.Content is Control) EditorToolStyles.TrackGlyph(button);
        button.Background = Brushes.Transparent;
        button.BorderBrush = Brushes.Transparent;
        button.Foreground = EditorButtonPalette.Foreground;
        button.Resources["ButtonBackgroundPointerOver"] = EditorButtonPalette.Hover;
        button.Resources["ButtonBackgroundPressed"] = EditorButtonPalette.Pressed;
        button.Resources["ButtonBackgroundDisabled"] = Brushes.Transparent;
        button.Resources["ButtonBorderBrushPointerOver"] = Brushes.Transparent;
        button.Resources["ButtonBorderBrushPressed"] = Brushes.Transparent;
        button.Resources["ButtonBorderBrushDisabled"] = Brushes.Transparent;
        button.Resources["ButtonForegroundPointerOver"] = EditorButtonPalette.Foreground;
        button.Resources["ButtonForegroundPressed"] = EditorButtonPalette.Foreground;
        button.Resources["ButtonForegroundDisabled"] = EditorButtonPalette.DisabledForeground;
    }
}
