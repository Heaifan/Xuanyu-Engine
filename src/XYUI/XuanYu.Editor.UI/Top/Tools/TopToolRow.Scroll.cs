using Avalonia;
using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private static Grid CreateScrollableStrip(ScrollViewer scroll)
    {
        var previous = new Button { Content = EditorIconGlyphs.Create(EditorIconPaths.Previous, 16, EditorTheme.TextSub) };
        var next = new Button { Content = EditorIconGlyphs.Create(EditorIconPaths.Next, 16, EditorTheme.TextSub) };
        foreach (var button in new[] { previous, next })
        {
            StyleButton(button); button.Height = button.MinHeight = 36;
            button.Width = button.MinWidth = 26;
            button.FontSize = 20; button.Padding = new Thickness(0);
            EditorToolStyles.TrackGlyph(button);
            button.IsVisible = false;
        }
        ToolTip.SetTip(previous, "向左滚动工具栏"); ToolTip.SetTip(next, "向右滚动工具栏");
        previous.Click += (_, _) => scroll.Offset = new Vector(Math.Max(0, scroll.Offset.X - 160), 0);
        next.Click += (_, _) => scroll.Offset = new Vector(Math.Min(Math.Max(0, scroll.Extent.Width - scroll.Viewport.Width), scroll.Offset.X + 160), 0);
        var strip = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ClipToBounds = true };
        Grid.SetColumn(scroll, 1); Grid.SetColumn(next, 2);
        strip.Children.Add(previous); strip.Children.Add(scroll); strip.Children.Add(next);
        scroll.ScrollChanged += (_, _) =>
        {
            double available = strip.Bounds.Width;
            bool overflow = scroll.Extent.Width > available + 0.5;
            previous.IsVisible = overflow && scroll.Offset.X > 0.5;
            next.IsVisible = overflow;
            next.IsEnabled = scroll.Offset.X + scroll.Viewport.Width < scroll.Extent.Width - 0.5;
        };
        return strip;
    }
}