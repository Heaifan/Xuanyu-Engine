using Avalonia.Controls;

namespace XuanYu.Editor.UI;

public static class EditorPrimaryButtonStyle
{
    public static void Apply(Button button)
    {
        button.Background = EditorButtonPalette.Primary;
        button.Foreground = EditorButtonPalette.PrimaryForeground; button.BorderBrush = EditorButtonPalette.Primary;
        button.Resources["ButtonBackgroundPointerOver"] = EditorButtonPalette.PrimaryHover;
        button.Resources["ButtonBackgroundPressed"] = EditorButtonPalette.PrimaryPressed;
        button.Resources["ButtonForegroundPointerOver"] = EditorButtonPalette.PrimaryForeground;
        button.Resources["ButtonForegroundPressed"] = EditorButtonPalette.PrimaryForeground;
        button.Resources["ButtonBorderBrushPointerOver"] = EditorButtonPalette.PrimaryHover;
        button.Resources["ButtonBorderBrushPressed"] = EditorButtonPalette.PrimaryPressed;
    }
}
