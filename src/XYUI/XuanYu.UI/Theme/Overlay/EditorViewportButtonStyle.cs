using Avalonia.Controls;

namespace XuanYu.Editor.UI;

public static class EditorViewportButtonStyle
{
    public static void Apply(Button button)
    {
        Paint(button, false);
        button.Resources["ButtonBackgroundDisabled"] = EditorButtonPalette.Disabled;
        button.Resources["ButtonForegroundDisabled"] = EditorButtonPalette.DisabledForeground;
        EditorToolStyles.TrackGlyph(button);
    }

    public static void Paint(Button button, bool active)
    {
        button.Background = active ? EditorButtonPalette.Selected : EditorButtonPalette.Overlay;
        button.Foreground = active ? EditorButtonPalette.SelectedForeground : EditorButtonPalette.Foreground;
        button.Resources["ButtonBackgroundPointerOver"] = active ? EditorButtonPalette.SelectedHover : EditorButtonPalette.Hover;
        button.Resources["ButtonBackgroundPressed"] = active ? EditorButtonPalette.SelectedPressed : EditorButtonPalette.Pressed;
        button.Resources["ButtonForegroundPointerOver"] = button.Foreground;
        button.Resources["ButtonForegroundPressed"] = button.Foreground;
    }
}