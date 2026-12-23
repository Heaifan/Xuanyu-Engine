using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorControlStyles
{
    public const double Height = 28, FontSize = 13, IconSize = 16, IconGap = 6;
    public static readonly Thickness Padding = new(8, 0);
    public static readonly CornerRadius Radius = new(4);

    public static void Install(Application app)
    {
        var r = app.Resources;
        r["ButtonBackground"] = EditorTheme.TabIdle;
        r["ButtonForeground"] = EditorTheme.TextMain;
        r["ButtonBorderBrush"] = EditorTheme.Border;
        r["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        r["ButtonBackgroundPressed"] = EditorTheme.Pressed;
        r["ButtonForegroundPointerOver"] = EditorTheme.TextMain;
        r["ButtonForegroundPressed"] = EditorTheme.TextMain;
        r["ButtonBorderBrushPointerOver"] = EditorTheme.Border;
        r["ButtonBorderBrushPressed"] = EditorTheme.Border;
        r["TextControlBackground"] = EditorTheme.InputBg;
        r["TextControlBackgroundPointerOver"] = EditorTheme.InputBg;
        r["TextControlBackgroundFocused"] = EditorTheme.InputBg;
        r["TextControlForeground"] = EditorTheme.TextMain;
        r["TextControlForegroundPointerOver"] = EditorTheme.TextMain;
        r["TextControlForegroundFocused"] = EditorTheme.TextMain;
        r["TextControlBorderBrush"] = EditorTheme.Border;
        r["TextControlBorderBrushPointerOver"] = EditorTheme.Border;
        r["TextControlBorderBrushFocused"] = EditorTheme.Accent;
        r["TextControlBorderThemeThicknessFocused"] = new Thickness(1);
        app.Styles.Add(new Style(s => s.OfType<Button>())
        {
            Setters =
            {
                new Setter(Button.MinHeightProperty, Height),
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
    }

    internal static void ApplyButton(Button button)
    {
        button.FontSize = FontSize;
        button.Height = Height;
        button.Padding = Padding;
        button.CornerRadius = Radius;
        button.BorderThickness = new Thickness(1);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
    }
}