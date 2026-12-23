using Avalonia.Controls;

namespace XuanYu.Editor.UI;

public static class EditorDangerButtonStyle
{
    public static void Apply(Button button)
    {
        button.Background = EditorButtonPalette.Danger;
        button.Foreground = EditorButtonPalette.DangerForeground;
        button.BorderBrush = EditorButtonPalette.DangerBorder;
        button.Resources["ButtonBackgroundPointerOver"] = EditorButtonPalette.DangerHover;
        button.Resources["ButtonBackgroundPressed"] = EditorButtonPalette.DangerPressed;
        button.Resources["ButtonForegroundPointerOver"] = EditorButtonPalette.DangerForeground;
        button.Resources["ButtonForegroundPressed"] = EditorButtonPalette.DangerForeground;
        button.Resources["ButtonBorderBrushPointerOver"] = EditorButtonPalette.DangerBorder;
        button.Resources["ButtonBorderBrushPressed"] = EditorButtonPalette.DangerBorder;
    }
}
