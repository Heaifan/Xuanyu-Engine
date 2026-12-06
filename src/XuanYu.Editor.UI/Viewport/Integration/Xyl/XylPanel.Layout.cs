using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Control BuildToolbar()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        void Tool(string label, string icon, Action action)
        {
            var button = new Button(); TopToolRow.ConfigureCompactTool(button, label, icon);
            ((StackPanel)button.Content!).Children[1].IsVisible = false;
            button.Width = 28; button.Padding = new Thickness(0);
            button.Click += (_, _) => Run(action); bar.Children.Add(button);
        }
        Tool("新建模型", "M3 1 H10 L14 5 V15 H3 Z M8 6 V12 M5 9 H11", () => Load(XylEditDocument.Blank()));
        Tool("衰减示例", "M2 2 V14 H14 M3 4 L6 8 L10 11 L14 12", () => Load(XylEditDocument.Decay()));
        Tool("应用表单", "M2 8 L6 12 L14 3", ApplyForm);
        Tool("放弃草稿", "M3 3 L13 13 M13 3 L3 13", () => Refresh(true));
        Tool("撤销", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () => History(false));
        Tool("重做", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13", () => History(true));
        Tool("检查模型", "M3 3 H13 V13 H3 Z M5 8 L7 10 L11 6", CheckModel);
        return bar;
    }
    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new($"*,{EditorContainerStyles.StatusHeight}") };
        _workspaceColumns = new Grid { ColumnDefinitions = new("242,6,*") };
        _workspaceColumns.ColumnDefinitions[0].MinWidth = 150;
        _workspaceColumns.ColumnDefinitions[2].MinWidth = 300;
        _workspace.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _workspace.VerticalContentAlignment = VerticalAlignment.Stretch;
        _modelPanel = BuildModelPanel();
        _experimentPanel = EditorContainerLayout.Section("实验", new TextBlock
        { Text = "实验配置与分析将在 XYL-02-D 接入。", Margin = new Thickness(12), Foreground = EditorTheme.TextSub });
        Place(_workspaceColumns, EditorContainerLayout.Frame(_resourceDock), 0, 0);
        Place(_workspaceColumns, Split(), 0, 1); Place(_workspaceColumns, _workspace, 0, 2);
        _objectPanel.BeforeViewChanged = CaptureWorkspaceWidths;
        _objectPanel.ViewChanged = UpdateWorkspaceColumns;
        Place(root, _workspaceColumns, 0, 0); Place(root, _status, 1, 0); return root;
    }
    private Control BuildModelPanel()
    {
        var columns = new Grid { ColumnDefinitions = new("*,6,300") };
        columns.ColumnDefinitions[0].MinWidth = 260; columns.ColumnDefinitions[2].MinWidth = 200;
        var form = new StackPanel { Spacing = 8, Margin = new Thickness(8) };
        form.Children.Add(Label("模型名称")); form.Children.Add(_name);
        form.Children.Add(Label("描述")); form.Children.Add(_description);
        form.Children.Add(Label("输入参数 · 数值或 true / false")); form.Children.Add(_parameters);
        form.Children.Add(Command("添加参数", AddDefaultParameter));
        form.Children.Add(Label("输出表达式")); form.Children.Add(_outputs);
        form.Children.Add(Command("添加输出", AddDefaultOutput));
        form.Children.Add(Command("应用表单", ApplyForm));
        Place(columns, EditorContainerLayout.Section("模型编辑", new ScrollViewer { Content = form }), 0, 0);
        Place(columns, Split(), 0, 1); Place(columns, EditorContainerLayout.Section("JSON 源码", _source), 0, 2);
        return columns;
    }
    private void SwitchWorkspace(int mode)
    {
        CaptureWorkspaceWidths();
        _mode = mode;
        _workspace.Content = mode switch { 0 => _objectPanel, 1 => _modelPanel, _ => _experimentPanel };
        _workspaceTools.Content = mode switch { 0 => _objectPanel.Toolbar, 1 => _modelTools, _ => null };
        for (int i = 0; i < _tabs.Length; i++) TopToolRow.Paint(_tabs[i], i == mode);
        UpdateWorkspaceColumns();
        Status(mode switch { 0 => "对象工作区", 1 when _sourceInvalid => "JSON 草稿无效，请修复或放弃。",
            1 when _formDraft => "表单草稿，请应用或放弃。", 1 => "模型工作区", _ => "实验工作区 · 待 D 阶段接入" });
    }
    private Button Command(string text, Action action)
    {
        var button = new Button { Content = text }; TopToolRow.StyleButton(button);
        button.Click += (_, _) => Run(action); return button;
    }
    private static TextBlock Label(string text) => new() { Text = text, FontWeight = FontWeight.SemiBold,
        Foreground = EditorTheme.TextMain };
    private static GridSplitter Split() => new() { ResizeDirection = GridResizeDirection.Columns,
        ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true, Background = EditorTheme.Border };
    private static void Place(Grid grid, Control child, int row, int column)
    { Grid.SetRow(child, row); Grid.SetColumn(child, column); grid.Children.Add(child); }
}