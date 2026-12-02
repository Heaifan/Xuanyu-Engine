using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Control BuildToolbar()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        string[] labels = ["类型", "组件", "模板", "组合", "预览"];
        for (int i = 0; i < labels.Length; i++)
        { int index = i; _modes[i] = Command(labels[i], () => SelectMode(index)); bar.Children.Add(_modes[i]); }
        bar.Children.Add(new Border { Width = 1, Height = 20, Background = EditorTheme.Border,
            Margin = new Thickness(3, 0), VerticalAlignment = VerticalAlignment.Center });
        bar.Children.Add(BuildSourceToolbar()); return bar;
    }
    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new("*,26") };
        var columns = new Grid { ColumnDefinitions = new("190,6,*,6,350") };
        columns.ColumnDefinitions[0].MinWidth = 150; columns.ColumnDefinitions[2].MinWidth = 250;
        columns.ColumnDefinitions[4].MinWidth = 250;
        var left = new Grid { RowDefinitions = new("Auto,Auto,*") };
        Place(left, _search, 0); Place(left, Actions(("+", "新建资源", NewResource), ("↻", "刷新", () => Refresh(false))), 1);
        Place(left, Scroll(_resources), 2);
        Place(columns, Section("资源浏览器", left), 0, 0); Place(columns, Split(GridResizeDirection.Columns), 0, 1);
        BuildEditorColumns(columns);
        Place(root, columns, 0); Place(root, _status, 1);
        return root;
    }
    private Control BuildSource()
    {
        var panel = new Grid { RowDefinitions = new("*,Auto,Auto") };
        ScrollViewer.SetHorizontalScrollBarVisibility(_source, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(_source, ScrollBarVisibility.Auto);
        Place(panel, _source, 0); Place(panel, _sourceFeedback, 1); Place(panel, _sourcePosition, 2);
        return panel;
    }
    private Control BuildSourceToolbar()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        void Add(string tip, string path, Action action)
        {
            var button = Command("", action, tip); button.Width = 28; button.Padding = new Thickness(6, 3);
            button.Content = new Path { Data = StreamGeometry.Parse(path), Width = 14, Height = 14,
                Stretch = Stretch.Uniform, Stroke = EditorTheme.TextSub, StrokeThickness = 1.3, Fill = Brushes.Transparent };
            bar.Children.Add(button);
        }
        Add("打开 JSON", "M1 4 H6 L8 6 H15 L12 14 H1 Z M1 4 V2 H7 L9 4 H14 V6", () => _ = OpenAsync());
        Add("保存 Ctrl+S", "M2 2 H12 L14 4 V14 H2 Z M5 2 V6 H11 V2 M5 14 V9 H11 V14", () => _ = SaveAsync(false));
        Add("另存为", "M2 2 H11 L14 5 V14 H2 Z M5 5 H10 M5 8 H9 M9 14 L14 9", () => _ = SaveAsync(true));
        Add("批量导入", "M2 7 V14 H14 V7 M8 1 V10 M4 6 L8 10 12 6", ShowImport);
        Add("撤销 Ctrl+Z", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () => History(false));
        Add("重做 Ctrl+Y", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13", () => History(true));
        Add("格式化 JSON", "M5 2 L2 5 V7 L1 8 2 9 V11 L5 14 M11 2 L14 5 V7 L15 8 14 9 V11 L11 14", () => Run(() => { RequireValidSource(); SyncSource(); }));
        Add("复制 JSON", "M5 5 H14 V14 H5 Z M2 11 V2 H11", () => _ = CopyAsync());
        Add("放弃未应用草稿", "M3 3 L13 13 M13 3 L3 13", () => { SyncSource(); Refresh(false); });
        return bar;
    }
    private static Button Command(string text, Action action, string? tip = null)
    {
        var button = new Button { Content = text }; TopToolRow.StyleButton(button);
        ToolTip.SetTip(button, tip ?? text); Avalonia.Automation.AutomationProperties.SetName(button, tip ?? text);
        button.Click += (_, _) => action(); return button;
    }
    private static Control Actions(params (string Text, string Tip, Action Run)[] commands)
    {
        var bar = new WrapPanel(); foreach (var command in commands) bar.Children.Add(Command(command.Text, command.Run, command.Tip)); return bar;
    }
    private static TextBlock Hint(string text) => new() { Text = text, FontSize = 12, Margin = new Thickness(6, 3),
        Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.Wrap };
    private static ScrollViewer Scroll(Control child) => new() { Content = child, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    private static void Place(Grid grid, Control child, int row, int column = 0)
    { Grid.SetRow(child, row); Grid.SetColumn(child, column); grid.Children.Add(child); }
    private static GridSplitter Split(GridResizeDirection direction) => new() { ResizeDirection = direction,
        ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true, Background = EditorTheme.Border };
    private static Control Section(string title, Control content)
    {
        var grid = new Grid { RowDefinitions = new("26,*") }; Place(grid, WorkspacePanelHeader.Create(title), 0); Place(grid, content, 1);
        return new Border { Child = grid, Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1) };
    }
}