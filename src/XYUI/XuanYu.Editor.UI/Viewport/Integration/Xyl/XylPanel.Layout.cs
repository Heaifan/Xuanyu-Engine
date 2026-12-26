using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private XylExperimentPanel Experiment => (XylExperimentPanel)_experimentPanel;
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
        Tool("新建模型", EditorIconPaths.NewFile, NewUnifiedModel);
        Tool("保存模型 Ctrl+S", EditorIconPaths.Save, () => SaveModel());
        Tool("另存为", EditorIconPaths.SaveAs, () => SaveModel(true));
        Tool("放弃草稿", EditorIconPaths.Close, () => Refresh(true));
        Tool("撤销", EditorIconPaths.Undo, () => History(false));
        Tool("重做", EditorIconPaths.Redo, () => History(true));
        Tool("检查模型", EditorIconPaths.Check, CheckModel);
        bar.Children.Add(EditorContainerLayout.Divider());
        bar.Children.Add(BuildModelModeTools());
        return bar;
    }
    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new($"*,{EditorContainerStyles.StatusHeight}") };
        _workspaceColumns = new Grid { ColumnDefinitions = new("260,6,*") };
        _workspaceColumns.ColumnDefinitions[0].MinWidth = 180;
        _workspaceColumns.ColumnDefinitions[2].MinWidth = 300;
        _workspace.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _workspace.VerticalContentAlignment = VerticalAlignment.Stretch;
        _modelPanel = BuildModelPanel(); _mathPanel = new(Status, NewUnifiedModel, ShowModelEditor);
        _experimentPanel = new XylExperimentPanel(Status, OpenObjectAsset, OpenModelAsset,
            ShowExperimentModelCopy, ShowExperimentObjectCopy, ReturnFromExperimentCopy, ShowModelEditor);
        Place(_workspaceColumns, EditorContainerLayout.Frame(_resourceDock), 0, 0);
        Place(_workspaceColumns, Split(), 0, 1); Place(_workspaceColumns, _workspace, 0, 2);
        _objectPanel.BeforeViewChanged = CaptureWorkspaceWidths;
        _objectPanel.ViewChanged = UpdateWorkspaceColumns;
        var footer = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = 8 };
        _status.TextTrimming = TextTrimming.CharacterEllipsis;
        Place(footer, _status, 0, 0); Place(footer, Experiment.OperationNotice, 0, 1);
        Place(root, _workspaceColumns, 0, 0); Place(root, footer, 1, 0); return root;
    }
    private Control BuildModelPanel()
    {
        var columns = new Grid { ColumnDefinitions = new("*,6,300") };
        columns.ColumnDefinitions[0].MinWidth = 260; columns.ColumnDefinitions[2].MinWidth = 200;
        _modelCenter.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _modelCenter.VerticalContentAlignment = VerticalAlignment.Stretch;
        _tableView = BuildModelTable(); _nodeView = BuildNodePreview();
        SwitchModelMode(false);
        Place(columns, _modelCenter, 0, 0);
        Place(columns, Split(), 0, 1); Place(columns, BuildModelSourceView(), 0, 2);
        return columns;
    }
    private void SwitchWorkspace(int mode, bool capture = true)
    {
        if (GuardExperimentCopy()) return;
        if (capture) CaptureWorkspaceWidths();
        _mode = mode;
        _workspace.Content = mode switch { 0 => _objectPanel, 1 => _mathActive ? _mathPanel : _compositeActive ? _compositePanel : _modelPanel, _ => _experimentPanel };
        _workspaceTools.Content = mode switch { 0 => _objectPanel.Toolbar, 1 => _mathActive ? _mathPanel.Toolbar : _compositeActive ? _compositePanel.Toolbar : _modelTools, _ => Experiment.Toolbar };
        for (int i = 0; i < _tabs.Length; i++) TopToolRow.Paint(_tabs[i], i == mode);
        UpdateWorkspaceColumns();
        if (mode == 0) _objectPanel.RefreshBoundSources();
        Experiment.OperationNotice.IsVisible = mode == 2;
        Grid.SetColumnSpan(_status, mode == 2 ? 1 : 2);
        Status(mode switch { 0 => "对象工作区", 1 when _mathActive => "数学模型工作区", 1 when _compositeActive => "旧版复合模型工作区",
            1 when _sourceInvalid => "JSON 草稿无效，请修复或放弃。", 1 when _formDraft => "表格草稿无效，请修复或放弃。",
            1 => "旧版模型工作区", _ => Experiment.WorkspaceCaption });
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
