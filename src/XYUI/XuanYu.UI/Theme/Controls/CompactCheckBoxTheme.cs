using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

public static class CompactCheckBoxTheme
{
    public static void Install(Application app)
    {
        app.Resources["CheckBoxMinHeight"] = 24d;
        app.Resources["CheckBoxPadding"] = new Thickness(2, 0, 0, 0);
        app.Styles.Add(new Style(s => s.OfType<CheckBox>())
        {
            Setters =
            {
                new Setter(CheckBox.MinHeightProperty, 24d),
                new Setter(CheckBox.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(CheckBox.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(CheckBox.VerticalContentAlignmentProperty, VerticalAlignment.Center),
                new Setter(CheckBox.PaddingProperty, new Thickness(2, 0, 0, 0)),
                new Setter(CheckBox.CornerRadiusProperty, new CornerRadius(2)),
                new Setter(CheckBox.HorizontalAlignmentProperty, HorizontalAlignment.Stretch)
            }
        });
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<CheckBox>(ResizeGlyph);
    }

    private static void ResizeGlyph(CheckBox _, TemplateAppliedEventArgs e)
    {
        // Fluent 将方框尺寸写死在模板中，普通样式 Setter 无法覆盖模板值。
        if (e.NameScope.Find<Border>("NormalRectangle") is not { } square) return;
        square.Width = square.Height = 13d;
        if (square.GetVisualParent() is not Grid host) return;
        host.Height = 24d;
        if (host.Children.OfType<Viewbox>().FirstOrDefault() is { } glyph)
            glyph.Width = glyph.Height = 13d;
    }
}