using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static partial class EditorControlStyles
{
    private static void InstallSlider(Application app)
    {
        var r = app.Resources;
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
    }
}
