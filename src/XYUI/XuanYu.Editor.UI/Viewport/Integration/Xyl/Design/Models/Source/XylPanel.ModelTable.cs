using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private readonly ContentControl _modelCenter = new();
    private readonly TextBlock _modelResult = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
    private Control _tableView = null!, _nodeView = null!;
    private Button _tableMode = null!, _nodeMode = null!;
    private bool _showNodes;

    private Control BuildModelModeTools()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        _tableMode = ModeButton("表格", EditorIconPaths.TableView, false);
        _nodeMode = ModeButton("节点", EditorIconPaths.NodeView, true);
        bar.Children.Add(_tableMode); bar.Children.Add(_nodeMode); return bar;
    }
    private Button ModeButton(string text, string icon, bool nodes)
    {
        var button = new Button(); TopToolRow.ConfigureCompactTool(button, text, icon, toolbar: true);
        button.Click += (_, _) => SwitchModelMode(nodes); return button;
    }
    private void SwitchModelMode(bool nodes)
    {
        _showNodes = nodes;
        _modelCenter.Content = nodes ? _nodeView : _tableView;
        TopToolRow.Paint(_tableMode, !nodes); TopToolRow.Paint(_nodeMode, nodes);
        if (nodes) RefreshNodePreview();
        PaintModelSelection(); ScrollModelSelection();
    }
    private Control BuildModelTable()
    {
        var table = new StackPanel { Spacing = EditorSpacing.Lg, Margin = new Thickness(EditorSpacing.Md), MinWidth = 676 };
        table.Children.Add(BuildModelInfo());
        table.Children.Add(TableSection("输入参数", _parameters, false, AddDefaultParameter));
        table.Children.Add(TableSection("输出表达式", _outputs, true, AddDefaultOutput));
        var scroll = new ScrollViewer { Content = table,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var body = new Grid { RowDefinitions = new("*,Auto"), RowSpacing = EditorSpacing.Sm };
        Place(body, scroll, 0, 0);
        Place(body, BuildModelDiagnostics(), 1, 0);
        return EditorContainerLayout.Section("模型编辑 · 表格", body);
    }
    private Control BuildModelInfo()
    {
        var info = new Grid { ColumnDefinitions = new("200,*"), RowDefinitions = new("Auto,Auto"),
            ColumnSpacing = EditorSpacing.Md, RowSpacing = EditorSpacing.Xs, Margin = new Thickness(EditorSpacing.Md) };
        Place(info, Label("模型名称"), 0, 0); Place(info, Label("描述"), 0, 1);
        Place(info, _name, 1, 0); Place(info, _description, 1, 1);
        return ModelSection("模型信息", null, info);
    }
    private Control TableSection(string title, StackPanel rows, bool output, Action add)
    {
        var body = new StackPanel { Spacing = 0, Children = { XylEditRow.Header(output), rows } };
        return ModelSection(title, Command(output ? "添加输出" : "添加参数", add), body);
    }
    private Control BuildModelDiagnostics()
    {
        _modelResult.VerticalAlignment = VerticalAlignment.Top;
        _modelResult.Margin = new Thickness(EditorSpacing.Lg, EditorSpacing.Md);
        var result = new ScrollViewer { Content = _modelResult, MinHeight = 56, MaxHeight = 104,
            HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var panel = ModelSection("计算预览 / 诊断", Command("检查模型", CheckModel), result);
        panel.Margin = new Thickness(EditorSpacing.Md, 0, EditorSpacing.Md, EditorSpacing.Md); return panel;
    }
    private static Border ModelSection(string title, Control? action, Control content)
    {
        var header = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Md };
        var label = Label(title); label.VerticalAlignment = VerticalAlignment.Center;
        Place(header, label, 0, 0);
        if (action is not null) Place(header, action, 0, 1);
        var bar = new Border { Child = header, Background = EditorTheme.PanelHeaderBg,
            Padding = new Thickness(EditorSpacing.Md, EditorSpacing.Micro), MinHeight = 34, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0, 0, 0, 1) };
        var body = new StackPanel { Children = { bar, content } };
        return new Border { Child = body, Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, ClipToBounds = true };
    }
    private void RefreshModelViews()
    {
        _modelResult.Text = "尚未计算当前模型，点击检查模型。";
        if (_showNodes) RefreshNodePreview();
    }
}