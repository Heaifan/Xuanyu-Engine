using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorContainerStyles
{
    public const double HeaderHeight = 28, TreeRowHeight = 24, StatusHeight = 24;
    public const double SplitterSize = 6, ScrollBarSize = 6, TreeIndent = 5;

    public static void Install(Application app)
    {
        app.Styles.Add(new Style(s => s.OfType<GridSplitter>())
        {
            Setters = { new Setter(GridSplitter.BackgroundProperty, EditorTheme.Border) }
        });
        app.Styles.Add(new Style(s => s.OfType<GridSplitter>().Class(":pointerover"))
        {
            Setters = { new Setter(GridSplitter.BackgroundProperty, EditorTheme.Accent) }
        });
        app.Styles.Add(new Style(s => s.OfType<GridSplitter>().Class(":pressed"))
        {
            Setters = { new Setter(GridSplitter.BackgroundProperty, EditorTheme.Accent) }
        });
        app.Styles.Add(new Style(s => s.OfType<ScrollBar>()
            .PropertyEquals(ScrollBar.OrientationProperty, Orientation.Vertical))
        {
            Setters = { new Setter(ScrollBar.WidthProperty, ScrollBarSize),
                new Setter(ScrollBar.MinWidthProperty, 0d) }
        });
        app.Styles.Add(new Style(s => s.OfType<ScrollBar>()
            .PropertyEquals(ScrollBar.OrientationProperty, Orientation.Horizontal))
        {
            Setters = { new Setter(ScrollBar.HeightProperty, ScrollBarSize),
                new Setter(ScrollBar.MinHeightProperty, 0d) }
        });
        app.Styles.Add(new Style(s => s.OfType<TabItem>())
        {
            Setters = { new Setter(TabItem.MinHeightProperty, HeaderHeight),
                new Setter(TabItem.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(TabItem.VerticalContentAlignmentProperty, VerticalAlignment.Center) }
        });
        app.Styles.Add(new Style(s => s.OfType<TreeViewItem>())
        {
            Setters = { new Setter(TreeViewItem.FontSizeProperty, EditorControlStyles.FontSize) }
        });
    }

    internal static void ApplyTreeRow(Button row)
    {
        row.Height = row.MinHeight = TreeRowHeight;
        row.Padding = new Thickness(0);
        row.CornerRadius = new CornerRadius(3);
        row.BorderThickness = new Thickness(2, 0, 0, 0);
        row.Background = Brushes.Transparent;
        row.BorderBrush = Brushes.Transparent;
        row.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        row.VerticalContentAlignment = VerticalAlignment.Stretch;
        row.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        row.Resources["ButtonBorderBrushPointerOver"] = Brushes.Transparent;
        row.Resources["ButtonBackgroundPressed"] = EditorTheme.Pressed;
        row.Resources["ButtonBorderBrushPressed"] = Brushes.Transparent;
    }

    internal static void PaintTreeRow(Button row, bool selected)
    {
        row.Background = selected ? EditorTheme.AccentSoft : Brushes.Transparent;
        row.BorderBrush = selected ? EditorTheme.Accent : Brushes.Transparent;
        row.Foreground = selected ? EditorTheme.Accent : EditorTheme.TextMain;
        row.Resources["ButtonBackgroundPointerOver"] = selected ? EditorTheme.AccentSoft : EditorTheme.Hover;
        row.Resources["ButtonBorderBrushPointerOver"] = row.BorderBrush;
        row.Resources["ButtonBackgroundPressed"] = selected ? EditorTheme.AccentSoft : EditorTheme.Pressed;
        row.Resources["ButtonBorderBrushPressed"] = row.BorderBrush;
    }
}