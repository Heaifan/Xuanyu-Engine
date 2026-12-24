using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorControlStyles
{
    public const double Height = 28, FontSize = EditorFontStyles.Body, IconSize = 16, IconGap = 6;
    public static readonly Thickness Padding = new(8, 0);
    public static readonly CornerRadius Radius = new(4);

    public static void Install(Application app)
    {
        var r = app.Resources;
        r["ButtonBackground"] = EditorButtonPalette.Normal;
        r["ButtonForeground"] = EditorButtonPalette.Foreground;
        r["ButtonBorderBrush"] = EditorButtonPalette.Border;
        r["ButtonBackgroundPointerOver"] = EditorButtonPalette.Hover;
        r["ButtonBackgroundPressed"] = EditorButtonPalette.Pressed;
        r["ButtonForegroundPointerOver"] = EditorButtonPalette.Foreground;
        r["ButtonForegroundPressed"] = EditorButtonPalette.Foreground;
        r["ButtonBorderBrushPointerOver"] = EditorButtonPalette.Border;
        r["ButtonBorderBrushPressed"] = EditorButtonPalette.Border;
        r["ButtonBackgroundDisabled"] = EditorButtonPalette.Disabled;
        r["ButtonForegroundDisabled"] = EditorButtonPalette.DisabledForeground;
        r["TextControlBackground"] = EditorTheme.InputBg;
        r["TextControlBackgroundPointerOver"] = EditorTheme.InputBg;
        r["TextControlBackgroundFocused"] = EditorTheme.InputBg;
        r["TextControlBackgroundDisabled"] = EditorTheme.PanelHeaderBg;
        r["TextControlForeground"] = EditorTheme.TextMain;
        r["TextControlForegroundPointerOver"] = EditorTheme.TextMain;
        r["TextControlForegroundFocused"] = EditorTheme.TextMain;
        r["TextControlForegroundDisabled"] = EditorTheme.TextMuted;
        r["TextControlBorderBrush"] = EditorTheme.Border;
        r["TextControlBorderBrushPointerOver"] = EditorTheme.Border;
        r["TextControlBorderBrushFocused"] = EditorTheme.Accent;
        r["TextControlBorderBrushDisabled"] = EditorTheme.Border;
        r["TextControlBorderThemeThicknessFocused"] = new Thickness(1);
        r["SliderHorizontalHeight"] = 24d;
        r["SliderVerticalWidth"] = 24d;
        r["SliderHorizontalThumbWidth"] = 12d;
        r["SliderHorizontalThumbHeight"] = 12d;
        r["SliderVerticalThumbWidth"] = 12d;
        r["SliderVerticalThumbHeight"] = 12d;
        r["SliderTrackThemeHeight"] = 4d;
        r["SliderTrackFill"] = EditorTheme.Border;
        r["SliderTrackFillPointerOver"] = EditorTheme.Border;
        r["SliderTrackFillPressed"] = EditorTheme.Border;
        r["SliderTrackFillDisabled"] = EditorTheme.PanelHeaderBg;
        r["SliderTrackValueFill"] = EditorTheme.Accent;
        r["SliderTrackValueFillPointerOver"] = EditorTheme.Accent;
        r["SliderTrackValueFillPressed"] = EditorTheme.Accent;
        r["SliderTrackValueFillDisabled"] = EditorTheme.TextMuted;
        r["SliderThumbBackground"] = EditorTheme.PanelBg;
        r["SliderThumbBackgroundPointerOver"] = EditorTheme.AccentSoft;
        r["SliderThumbBackgroundPressed"] = EditorTheme.Accent;
        r["SliderThumbBackgroundDisabled"] = EditorTheme.PanelHeaderBg;
        app.Styles.Add(new Style(s => s.OfType<Slider>())
        {
            Setters =
            {
                new Setter(Slider.MinHeightProperty, 24d),
                new Setter(Slider.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(Slider.FontSizeProperty, FontSize)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<Button>())
        {
            Setters =
            {
                new Setter(Button.MinHeightProperty, Height),
                new Setter(Button.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(Button.FontSizeProperty, FontSize),
                new Setter(Button.PaddingProperty, Padding),
                new Setter(Button.CornerRadiusProperty, Radius),
                new Setter(Button.BorderThicknessProperty, new Thickness(1)),
                new Setter(Button.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
                new Setter(Button.VerticalContentAlignmentProperty, VerticalAlignment.Center)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<TextBox>())
        {
            Setters =
            {
                new Setter(TextBox.MinHeightProperty, Height),
                new Setter(TextBox.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(TextBox.FontSizeProperty, FontSize),
                new Setter(TextBox.PaddingProperty, Padding),
                new Setter(TextBox.CornerRadiusProperty, Radius),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(1)),
                new Setter(TextBox.VerticalContentAlignmentProperty, VerticalAlignment.Center)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<TextBox>()
            .PropertyEquals(TextBox.AcceptsReturnProperty, true))
        {
            Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8, 5)),
                new Setter(TextBox.VerticalContentAlignmentProperty, VerticalAlignment.Top)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<TextBox>()
            .PropertyEquals(TextBox.IsReadOnlyProperty, true))
        {
            Setters =
            {
                new Setter(TextBox.BackgroundProperty, EditorTheme.PanelHeaderBg),
                new Setter(TextBox.ForegroundProperty, EditorTheme.TextSub)
            }
        });
    }
    public static void ApplyButton(Button button)
    {
        button.FontFamily = EditorFontStyles.Ui;
        button.FontSize = FontSize;
        button.Height = Height;
        button.Padding = Padding;
        button.CornerRadius = Radius;
        button.BorderThickness = new Thickness(1);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
    }
}
