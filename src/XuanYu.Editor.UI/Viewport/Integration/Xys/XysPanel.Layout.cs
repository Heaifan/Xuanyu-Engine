using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private readonly TextBlock _resourceCount = Hint("0 项资源"), _packageCaption = Hint("当前资源包 · 尚未关联文件");
    private Control BuildToolbar()
    {
        var layout = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = 6, VerticalAlignment = VerticalAlignment.Center };
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        string[] labels = ["属性", "组件", "实体"];
        string[] icons = ["M4 2 H10 L13 5 V14 H4 Z M10 2 V5 H13 M6 8 H11 M6 11 H11", "M2 2 H14 V14 H2 Z M8 2 V14 M2 8 H14", "M8 1 L14 5 V11 L8 15 2 11 V5 Z M2 5 L8 9 14 5 M8 9 V15"];
        for (int i = 0; i < labels.Length; i++)
        { int index = i; _modes[i] = LabeledCommand(labels[i], icons[i], () => SelectMode(index)); _modes[i].MinWidth = 72; bar.Children.Add(_modes[i]); }
        bar.Children.Add(EditorContainerLayout.Divider()); bar.Children.Add(BuildFileCommands());
        Place(layout, bar, 0); return layout;
    }
    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new($"*,{EditorContainerStyles.StatusHeight}") };
        var columns = new Grid { ColumnDefinitions = new("260,6,*,6,0.55*") };
        columns.ColumnDefinitions[0].MinWidth = 150; columns.ColumnDefinitions[2].MinWidth = 250;
        columns.ColumnDefinitions[4].MinWidth = 240;
        Place(columns, Section("资源浏览器", BuildResourceArea()), 0, 0);
        Place(columns, Split(GridResizeDirection.Columns), 0, 1); BuildEditorColumns(columns);
        Place(root, columns, 0); Place(root, _status, 1); return root;
    }
    private Control BuildResourceArea()
    {
        var area = new Grid { RowDefinitions = new("Auto,*,Auto") };
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        tools.Children.Add(IconCommand("新建资源", "M8 2 V14 M2 8 H14", NewResource));
        tools.Children.Add(IconCommand("打开项目资源包", "M1 4 H6 L8 6 H15 L12 14 H1 Z", () => _ = OpenAsync()));
        tools.Children.Add(IconCommand("刷新资源", "M13 6 A5 5 0 1 0 13 11 M13 2 V6 H9", () => Refresh(false)));
        var search = new Grid(); _search.Padding = new Thickness(28,0,8,0); search.Children.Add(_search);
        var glyph = ToolGlyph("M10 10 L14 14 M11 7 A4 4 0 1 1 3 7 A4 4 0 1 1 11 7");
        glyph.HorizontalAlignment = HorizontalAlignment.Left; glyph.Margin = new Thickness(7,0,0,0); search.Children.Add(glyph);
        _packageCaption.Margin = new Thickness(0); _packageCaption.FontSize = 11;
        _packageCaption.TextWrapping = TextWrapping.NoWrap; _packageCaption.TextTrimming = TextTrimming.CharacterEllipsis;
        var header = new StackPanel { Spacing = 5, Children = { tools, search, _packageCaption } };
        Place(area, new Border { Child = header, Padding = new Thickness(8,6), BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1) }, 0);
        _resources.Margin = new Thickness(0,6,0,0); Place(area, new ScrollViewer { Content = _resources,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto }, 1);
        Place(area, new Border { Child = _resourceCount, Margin = new Thickness(9,0), Padding = new Thickness(0,5),
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,0) }, 2); return area;
    }
    private void RefreshPackageCaption()
    {
        _packageCaption.Text = "当前资源包 · " + (_path is null ? "尚未关联文件" : Path.GetFileName(_path));
        ToolTip.SetTip(_packageCaption, _path ?? "保存后关联当前项目 Entities 资源包。");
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
    private static GridSplitter Split(GridResizeDirection direction)
    {
        var split = new GridSplitter { ResizeDirection = direction, ResizeBehavior = GridResizeBehavior.PreviousAndNext,
            ShowsPreview = true, Background = EditorTheme.WindowBg };
        split.PointerEntered += (_, _) => split.Background = EditorTheme.Accent;
        split.PointerExited += (_, _) => split.Background = EditorTheme.WindowBg; return split;
    }
    private static Control Section(string title, Control content) => EditorContainerLayout.Section(title, content);
}