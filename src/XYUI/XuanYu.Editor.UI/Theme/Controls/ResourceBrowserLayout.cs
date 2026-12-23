using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal static class ResourceBrowserLayout
{
    internal static void Compose(Grid host, Control tools, Control tabs, TextBox search,
        Control body, TextBlock count, Control? caption = null)
    {
        host.RowDefinitions = new("30,Auto,*,24");
        var header = WorkspacePanelHeader.Create("资源浏览器");
        header.Height = 30;
        header.Padding = new Thickness(5, 0, 3, 0);
        var title = (Control)header.Child!;
        header.Child = null;
        var row = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 2 };
        row.Children.Add(title); Grid.SetColumn(tools, 1); row.Children.Add(tools);
        header.Child = row; Add(host, header, 0);
        var filters = new StackPanel { Spacing = 4, Margin = new Thickness(6, 4) };
        filters.Children.Add(tabs); filters.Children.Add(Search(search));
        if (caption is not null) filters.Children.Add(caption);
        Add(host, filters, 1);
        if (body is ScrollViewer scroll)
        {
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.Background = Brushes.Transparent;
        }
        Add(host, body, 2);
        count.Margin = new Thickness(0); count.FontSize = 11;
        count.VerticalAlignment = VerticalAlignment.Center;
        count.TextWrapping = TextWrapping.NoWrap;
        count.TextTrimming = TextTrimming.CharacterEllipsis;
        Add(host, new Border { Child = count, Padding = new Thickness(8, 0),
            Background = EditorTheme.PanelHeaderBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0, 1, 0, 0) }, 3);
    }

    internal static Button Tool(string label, string geometry, Action action)
    {
        var button = new Button(); EditorToolStyles.ApplyButton(button);
        button.Width = 24; button.MinWidth = 0; button.Height = button.MinHeight = 24;
        button.Padding = new Thickness(4, 0);
        var icon = Glyph(geometry);
        icon.Bind(Path.StrokeProperty, new Avalonia.Data.Binding(nameof(Button.Foreground)) { Source = button });
        button.Content = icon; ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
        button.Click += (_, _) => action(); return button;
    }

    private static Grid Search(TextBox search)
    {
        search.PlaceholderText = "搜索资源名称…";
        search.Height = search.MinHeight = 26; search.Padding = new Thickness(26, 0, 8, 0);
        search.Margin = new Thickness(0); search.HorizontalAlignment = HorizontalAlignment.Stretch;
        search.VerticalContentAlignment = VerticalAlignment.Center;
        var icon = Glyph("M10 10 L14 14 M11 7 A4 4 0 1 1 3 7 A4 4 0 1 1 11 7");
        icon.HorizontalAlignment = HorizontalAlignment.Left; icon.Margin = new Thickness(6, 0, 0, 0);
        return new Grid { Children = { search, icon } };
    }

    private static Path Glyph(string geometry) => new()
    {
        Data = StreamGeometry.Parse(geometry), Width = 16, Height = 16,
        Stretch = Stretch.Uniform, Stroke = EditorTheme.TextSub, StrokeThickness = 1.3,
        Fill = Brushes.Transparent, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false
    };

    private static void Add(Grid host, Control child, int row)
    { Grid.SetRow(child, row); host.Children.Add(child); }
}
