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
        ApplyButton(button);
        if (!button.Classes.Contains("top-command")) button.Classes.Add("top-command");
        button.Width = double.NaN; button.MinWidth = 0;
        button.Height = button.MinHeight = toolbar ? 46 : 28;
        button.MinWidth = toolbar ? 48 : 0;
        button.Padding = toolbar ? new Thickness(4, 2) : new Thickness(6, 0);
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
            icon.Width = geometry.Bounds.Width * 1.1;
            icon.Height = geometry.Bounds.Height * 1.1;
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.StrokeLineCap = PenLineCap.Round; icon.StrokeJoin = PenLineJoin.Round;
            glyph = new Grid { Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center, Children = { icon } };
        }
        var text = new TextBlock { Text = shortLabel ?? label, FontFamily = EditorFontStyles.Ui,
            FontSize = toolbar ? EditorFontStyles.Body : EditorFontStyles.Secondary,
            Foreground = button.Foreground, TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        button.Content = new StackPanel { Orientation = toolbar ? Orientation.Vertical : Orientation.Horizontal,
            Spacing = toolbar ? 1 : 4, VerticalAlignment = VerticalAlignment.Center,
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
        if (glyph is Path icon) icon.Stroke = brush;
        else if (glyph is Border bar) bar.Background = brush;
        else if (glyph is Canvas dots)
            foreach (var child in dots.Children)
                if (child is Avalonia.Controls.Shapes.Ellipse dot) dot.Fill = brush;
    }
}