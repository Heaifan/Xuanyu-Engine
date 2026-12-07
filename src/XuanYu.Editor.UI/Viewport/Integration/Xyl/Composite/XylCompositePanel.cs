using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylCompositePanel : Grid
{
    private readonly XylCompositeEditSession _session = new();
    private readonly StackPanel _rows = new() { Spacing = 10, Margin = new Thickness(8), MinWidth = 510 };
    private readonly TextBlock _result = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8) };
    private readonly Action<string> _status;
    private readonly Action<string, Control, Action> _dialog;
    private ProjectResources? _resources;
    private LeftProjectPanel? _commands;
    private ProjectResources ResourcesOfModel => _resources ?? throw new InvalidOperationException("请先打开项目。");
    private XylCompositeDefinition Definition => _session.Definition;
    internal Control Toolbar { get; }
    internal bool HasPendingEdits => _session.IsDirty || (_source.Text ?? "") != _snapshot;

    internal XylCompositePanel(Action<string> status, Action<string, Control, Action> dialog, Action basic, Action composite)
    {
        _status = status; _dialog = dialog;
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        tools.Children.Add(Button("新建基础", basic)); tools.Children.Add(Button("新建复合", composite));
        tools.Children.Add(Button("保存", () => Save(false))); tools.Children.Add(Button("另存为", () => Save(true)));
        tools.Children.Add(Button("撤销", () => History(false))); tools.Children.Add(Button("重做", () => History(true)));
        tools.Children.Add(Button("检查模型", Evaluate)); Toolbar = tools;
        ColumnDefinitions = new("*,6,300"); ColumnDefinitions[0].MinWidth = 260; ColumnDefinitions[2].MinWidth = 200;
        var center = new Grid { RowDefinitions = new("*,Auto") };
        center.Children.Add(new ScrollViewer { Content = _rows, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        Place(center, 0, 1, Section("计算预览 / 诊断", Button("检查模型", Evaluate),
            new ScrollViewer { Content = _result, MinHeight = 64, MaxHeight = 130 }));
        Place(this, 0, 0, EditorContainerLayout.Section("复合模型编辑 · 装配表", center));
        Place(this, 1, 0, new GridSplitter { ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, Background = EditorTheme.Border });
        Place(this, 2, 0, BuildSource()); WireSource();
        Refresh(true);
    }
    internal void Bind(ProjectResources? resources, LeftProjectPanel commands) { _resources = resources; _commands = commands; }
    internal void New() { _session.New(); Refresh(true); }
    internal void Open(string path)
    { _session.Open(ResourcesOfModel, path); Refresh(true); _commands?.LocateToolResource(path); }
    internal void End() { _resources = null; _commands = null; New(); }
    private void Run(Action action)
    { try { action(); } catch (Exception error) { _result.Text = error.Message; _status(error.Message); } }
    private Button Button(string text, Action action) => EditorPropertyChoices.Button(text, text, () => Run(action));
    private static void Place(Grid grid, int column, int row, Control child) => EditorPropertyChoices.Place(grid, child, column, row);
    private void Apply(XylCompositeDefinition definition)
    { RequireSource(); _session.Apply(ResourcesOfModel, definition); Refresh(true); }
    internal void HandleKeys(KeyEventArgs e)
    {
        if (e.Key == Key.S) { e.Handled = true; Run(() => Save((e.KeyModifiers & KeyModifiers.Shift) != 0)); }
        else if (e.Key == Key.Z) { e.Handled = true; Run(() => History((e.KeyModifiers & KeyModifiers.Shift) != 0)); }
        else if (e.Key == Key.Y) { e.Handled = true; Run(() => History(true)); }
    }
}