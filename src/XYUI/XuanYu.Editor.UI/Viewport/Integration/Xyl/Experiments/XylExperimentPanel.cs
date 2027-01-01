using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel : Grid
{
    private readonly XylExperimentSession _session = new();
    private readonly Action<string> _status;
    private readonly Action<string> _openObject, _openModel;
    private readonly Action<XylMathPanel, Action> _showModelCopy;
    private readonly Action<XylObjectPanel, Action> _showObjectCopy;
    private readonly Action _returnFromCopy;
    private readonly Action<string, Control, Action> _showModelEditor;
    private ProjectResources? _resources;
    private LeftProjectPanel? _commands;
    private readonly StackPanel _objects = new(), _models = new(), _results = new();
    private readonly ContentControl _resultTools = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _summary = new(), _progressText = new() { Text = "尚未运行" };
    private readonly ProgressBar _progress = new() { Minimum = 0, Height = 5 };
    private readonly TextBox _seed = new(), _repeats = new(), _budget = new();
    private CancellationTokenSource? _running;
    private int _page;
    internal Control Toolbar { get; }
    internal string WorkspaceCaption => _showNodes ? "实验工作区 · 网格视图" : "实验工作区 · 表格视图";
    internal XylExperimentPanel(Action<string> status, Action<string> openObject, Action<string> openModel,
        Action<XylMathPanel, Action> showModelCopy, Action<XylObjectPanel, Action> showObjectCopy, Action returnFromCopy,
        Action<string, Control, Action> showModelEditor)
    {
        _status = status; _openObject = openObject; _openModel = openModel;
        _showModelCopy = showModelCopy; _showObjectCopy = showObjectCopy; _returnFromCopy = returnFromCopy;
        _showModelEditor = showModelEditor;
        Toolbar = BuildTools(); BuildFixedLayout();
        WireDrop(); Refresh(); MarkExperimentSaved(null);
    }
    internal void Bind(ProjectContext context, LeftProjectPanel commands)
    { if (!ReferenceEquals(_resources, context.Resources)) End(); _resources = context.Resources; _commands = commands; }
    internal void End()
    { _running?.Cancel(); _running = null; _experimentAssetId = null; _resources = null; _commands = null; _session.Reset(); ResetExperimentPresentation(); Refresh(); MarkExperimentSaved(null); SetOperationNotice("等待导入对象或模型", neutral: true); }
    private void Run(Action action)
    { try { action(); } catch (Exception error) { _status("实验：" + error.Message); _summary.Text = error.Message; SetOperationNotice("操作失败：" + error.Message, error: true); } }
    private void Edit(Action action)
    { if (_running is not null) throw new InvalidOperationException("请先结束或取消实验。");
        if (_localModelEditor is not null || _localObjectEditor is not null)
            throw new InvalidOperationException("请先应用或放弃实验副本。");
        if (_sourceInvalid) throw new InvalidOperationException("请先修复源码 JSON 草稿。");
        var before = _session.State;
        action(); Refresh();
        if (!ReferenceEquals(before, _session.State))
        {
            SyncSourceFromSession();
            AutoSaveExperiment();
        }
    }
    private static void Place(Grid grid, Control child, int row, int column)
    { SetRow(child, row); SetColumn(child, column); grid.Children.Add(child); }
    private static Button ButtonFor(string text, Action action)
    { var b = new Button { Content = text }; TopToolRow.StyleButton(b); b.Click += (_, _) => action(); return b; }
    private static TextBlock Label(string text) => new() { Text = text, Foreground = EditorTheme.TextSub,
        VerticalAlignment = VerticalAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private static StackPanel Line() => new() { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Sm, Margin = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro) };
}