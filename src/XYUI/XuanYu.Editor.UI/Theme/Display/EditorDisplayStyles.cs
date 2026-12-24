using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorDisplayStyles
{
    public const string LabelClass = "xy-label", ValueClass = "xy-value", HintClass = "xy-hint";

    public static void Install(Application app)
    {
        app.Styles.Add(new Style(s => s.OfType<TextBlock>().Class(LabelClass))
        {
            Setters = { new Setter(TextBlock.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(TextBlock.FontSizeProperty, EditorFontStyles.Body),
                new Setter(TextBlock.ForegroundProperty, EditorTheme.TextMain),
                new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center) }
        });
        app.Styles.Add(new Style(s => s.OfType<TextBlock>().Class(ValueClass))
        {
            Setters = { new Setter(TextBlock.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(TextBlock.FontSizeProperty, EditorFontStyles.Body),
                new Setter(TextBlock.ForegroundProperty, EditorTheme.TextMain),
                new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right),
                new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center) }
        });
        app.Styles.Add(new Style(s => s.OfType<TextBlock>().Class(HintClass))
        {
            Setters = { new Setter(TextBlock.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(TextBlock.FontSizeProperty, EditorFontStyles.Caption),
                new Setter(TextBlock.ForegroundProperty, EditorTheme.TextSub) }
        });
        app.Styles.Add(new Style(s => s.OfType<ProgressBar>())
        {
            Setters = { new Setter(ProgressBar.BackgroundProperty, EditorTheme.Border),
                new Setter(ProgressBar.ForegroundProperty, EditorTheme.Accent),
                new Setter(ProgressBar.CornerRadiusProperty, new CornerRadius(4)) }
        });
        app.Styles.Add(new Style(s => s.OfType<ProgressBar>()
            .PropertyEquals(ProgressBar.OrientationProperty, Orientation.Horizontal))
        {
            Setters = { new Setter(ProgressBar.MinHeightProperty, 8d),
                new Setter(ProgressBar.MinWidthProperty, 0d) }
        });
    }
}