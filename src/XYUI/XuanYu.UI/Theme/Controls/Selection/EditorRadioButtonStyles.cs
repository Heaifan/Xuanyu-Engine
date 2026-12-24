using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorRadioButtonStyles
{
    public static void Install(Application app)
    {
        app.Styles.Add(new Style(s => s.OfType<RadioButton>())
        {
            Setters =
            {
                new Setter(RadioButton.MinHeightProperty, 24d),
                new Setter(RadioButton.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(RadioButton.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(RadioButton.PaddingProperty, new Thickness(4, 0)),
                new Setter(RadioButton.HorizontalAlignmentProperty, HorizontalAlignment.Stretch),
                new Setter(RadioButton.HorizontalContentAlignmentProperty, HorizontalAlignment.Left),
                new Setter(RadioButton.VerticalContentAlignmentProperty, VerticalAlignment.Center)
            }
        });
    }
}
