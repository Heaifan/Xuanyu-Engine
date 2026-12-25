using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Controls.Primitives;
using Avalonia.Data;

namespace XuanYu.Editor.UI;

public static class EditorSelectionStyles
{
    public const double SelectorHeight = EditorControlStyles.Height, ItemHeight = 26, DropDownHeight = 260;
    public static readonly CornerRadius SelectorRadius = EditorControlStyles.RadiusStandard;

    public static void Install(Application app)
    {
        var r = app.Resources;
        r["ComboBoxMinHeight"] = SelectorHeight;
        r["ComboBoxPadding"] = EditorControlStyles.Padding;
        r["ComboBoxBackground"] = EditorTheme.InputBg;
        r["ComboBoxBackgroundPointerOver"] = EditorTheme.Hover;
        r["ComboBoxBackgroundPressed"] = EditorTheme.Pressed;
        r["ComboBoxBorderBrush"] = EditorTheme.Border;
        r["ComboBoxBorderBrushPointerOver"] = EditorTheme.Border;
        r["ComboBoxBorderBrushPressed"] = EditorTheme.Border;
        r["ComboBoxBackgroundBorderBrushFocused"] = EditorTheme.Accent;
        r["ComboBoxForeground"] = EditorTheme.TextMain;
        r["ComboBoxForegroundFocused"] = EditorTheme.TextMain;
        r["ComboBoxDropDownGlyphForeground"] = EditorTheme.TextSub;
        r["ComboBoxDropDownGlyphForegroundFocused"] = EditorTheme.Accent;
        r["ComboBoxDropDownBackground"] = EditorTheme.PanelBg;
        r["ComboBoxDropDownBorderBrush"] = EditorTheme.Border;
        r["ComboBoxItemForeground"] = EditorTheme.TextMain;
        r["ComboBoxItemBackgroundPointerOver"] = EditorTheme.Hover;
        r["ComboBoxItemBackgroundSelected"] = EditorTheme.AccentSoft;
        r["ComboBoxItemForegroundSelected"] = EditorTheme.Accent;
        r["ComboBoxItemBackgroundSelectedPointerOver"] = EditorTheme.AccentSoft;
        r["ComboBoxItemForegroundSelectedPointerOver"] = EditorTheme.Accent;
        r["ComboBoxItemThemePadding"] = new Thickness(8, 0);
        r["TreeViewItemForeground"] = EditorTheme.TextMain;
        r["TreeViewItemBackgroundSelected"] = EditorTheme.AccentSoft;
        r["TreeViewItemForegroundSelected"] = EditorTheme.Accent;
        r["TreeViewItemBackgroundSelectedPointerOver"] = EditorTheme.AccentSoft;
        r["TreeViewItemForegroundSelectedPointerOver"] = EditorTheme.Accent;
        r["TreeViewItemBackgroundPointerOver"] = EditorTheme.Hover;
        app.Styles.Add(new Style(s => s.OfType<ComboBox>())
        {
            Setters = {
                new Setter(ComboBox.MinHeightProperty, SelectorHeight),
                new Setter(ComboBox.MaxDropDownHeightProperty, DropDownHeight),
                new Setter(ComboBox.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(ComboBox.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(ComboBox.PaddingProperty, EditorControlStyles.Padding),
                new Setter(ComboBox.CornerRadiusProperty, SelectorRadius),
                new Setter(ComboBox.BorderThicknessProperty, EditorControlStyles.BorderThicknessStandard),
                new Setter(ComboBox.VerticalContentAlignmentProperty, VerticalAlignment.Center)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<ComboBoxItem>())
        {
            Setters = {
                new Setter(ComboBoxItem.MinHeightProperty, ItemHeight),
                new Setter(ComboBoxItem.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(ComboBoxItem.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(ComboBoxItem.PaddingProperty, new Thickness(8, 0)),
                new Setter(ComboBoxItem.VerticalContentAlignmentProperty, VerticalAlignment.Center)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<TreeViewItem>())
        {
            Setters = { new Setter(TreeViewItem.MinHeightProperty, 24d),
                new Setter(TreeViewItem.CornerRadiusProperty, EditorControlStyles.RadiusCompact) }
        });
        app.Styles.Add(new Style(s => s.OfType<ComboBox>().Template().OfType<Popup>().Name("PART_Popup"))
        {
            Setters = { new Setter(Popup.MaxWidthProperty,
                new Binding("Bounds.Width") { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) }) }
        });
        app.Styles.Add(new Style(s => s.OfType<ComboBoxItem>().Descendant().OfType<TextBlock>())
        {
            Setters = { new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis) }
        });
        EditorSelectionGlyphs.Install(app);
    }

    public static void ApplyCombo(ComboBox combo)
    {
        combo.Height = SelectorHeight;
        combo.MinHeight = SelectorHeight;
        combo.MinWidth = 0;
        combo.FontFamily = EditorFontStyles.Ui;
        combo.FontSize = EditorControlStyles.FontSize;
        combo.Padding = EditorControlStyles.Padding;
        combo.CornerRadius = SelectorRadius;
        combo.Background = EditorTheme.InputBg;
        combo.Foreground = EditorTheme.TextMain;
        combo.BorderBrush = EditorTheme.Border;
        combo.BorderThickness = EditorControlStyles.BorderThicknessStandard;
        combo.HorizontalAlignment = HorizontalAlignment.Stretch;
        combo.VerticalContentAlignment = VerticalAlignment.Center;
    }
}