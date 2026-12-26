using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

public static partial class EditorToolStyles
{
    public static void TrackGlyph(Button button)
    {
        button.PropertyChanged -= OnGlyphChanged;
        button.PropertyChanged += OnGlyphChanged;
        PaintGlyph(button);
    }

    private static void OnGlyphChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Button.ForegroundProperty || e.Property == Button.IsEffectivelyEnabledProperty ||
            e.Property == Button.ContentProperty)
            PaintGlyph((Button)sender!);
    }

    private static void PaintGlyph(Button button)
    {
        var brush = button.IsEffectivelyEnabled ? button.Foreground : EditorButtonPalette.DisabledForeground;
        var glyph = button.Content;
        if (glyph is StackPanel panel && panel.Children.Count == 2 && panel.Children[1] is TextBlock text)
        {
            text.Foreground = brush;
            glyph = panel.Children[0];
        }
        if (glyph is Grid frame && frame.Children.Count == 1) glyph = frame.Children[0];
        if (glyph is Path icon) EditorIconGlyphs.Paint(icon, brush);
        else if (glyph is PathIcon pathIcon) pathIcon.Foreground = brush;
        else if (glyph is Viewbox vector) EditorIconGlyphs.Paint(vector, brush);
        else if (glyph is Border bar) bar.Background = brush;
        else if (glyph is Canvas dots)
            foreach (var child in dots.Children)
                if (child is Avalonia.Controls.Shapes.Ellipse dot) dot.Fill = brush;
    }
}
