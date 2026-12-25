using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static partial class EditorSelectionStyles
{
    private static void InstallPopupLayout(Application app)
    {
        app.Styles.Add(new Style(s => s.OfType<ComboBox>().Template().OfType<Popup>().Name("PART_Popup"))
        {
            Setters = { new Setter(Popup.WidthProperty,
                new Binding("Bounds.Width") { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) }) }
        });
        app.Styles.Add(new Style(s => s.OfType<ComboBoxItem>().Descendant().OfType<TextBlock>())
        {
            Setters = { new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis),
                new Setter(ToolTip.TipProperty, new Binding("Text") { RelativeSource = new RelativeSource(RelativeSourceMode.Self) }) }
        });
    }
}
