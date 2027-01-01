using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel : Grid
{
    private readonly XylMathEditSession _session = new();
    private readonly Action<string> _status;
    private readonly Action<string, Control, Action> _dialog;
    private readonly StackPanel _table = new() { Margin = new Thickness(EditorSpacing.Sm), Spacing = EditorSpacing.Sm };
    private readonly TextBlock _result = new() { Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs), TextWrapping = TextWrapping.Wrap, FontSize = 12 };
    private ProjectResources? _resources;
    private LeftProjectPanel? _commands;
    private ProjectResources ResourcesOfModel => _resources ?? throw new InvalidOperationException("请先打开项目。");
    internal Control Toolbar { get; }
    internal Guid? AssetId => _session.AssetId;
    internal bool HasPendingEdits => _session.IsDirty || (_source.Text ?? "") != _snapshot || _formDraft || HasPendingNames || _inspectorPending?.Invoke() == true;

    internal XylMathPanel(Action<string> status, Action newModel, Action<string, Control, Action> dialog, bool experimentCopy = false)
    {
        _status = status; _dialog = dialog; _experimentCopy = experimentCopy; Toolbar = BuildTools(newModel);
        ColumnDefinitions = new("*,6,*,6,240");
        ColumnDefinitions[4].MinWidth = 220;
        var center = new Grid { RowDefinitions = new($"*,6,{PreviewDefaultHeight}") };
        _mathCenter = center;
        center.RowDefinitions[0].MinHeight = 120; center.RowDefinitions[2].MinHeight = PreviewMinHeight;
        _tableView = BuildTable(); _graphView = BuildGraph();
        _centerView.Content = _tableView; center.Children.Add(_centerView);
        Place(center, new GridSplitter { ResizeDirection = GridResizeDirection.Rows,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch, Background = EditorTheme.Border }, 1, 0);
        Place(center, BuildResults(), 2, 0);
        Place(this, XylWorkspaceVisuals.Pane("模型工作台", "Types/xyl-model", center, XylExperimentPalette.Model), 0, 0);
        Place(this, new GridSplitter { ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, Background = EditorTheme.Border }, 0, 1);
        _mathSourceView = XylWorkspaceVisuals.SourceFrame(BuildSource(), XylExperimentPalette.Model);
        _mathInspectorView = BuildMathInspector();
        Place(this, _mathSourceView, 0, 2);
        Place(this, new GridSplitter { ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true, Background = EditorTheme.Border }, 0, 3);
        Place(this, _mathInspectorView, 0, 4); SetMathView(0);
        WireSource(); Refresh(true);
    }
    internal void Bind(ProjectContext context, LeftProjectPanel commands)
    { _layoutContext = context; _resources = context.Resources; _commands = commands; }
    internal void New() { PersistGraphLayout(true); _session.New(); ResetGraph(); Refresh(true); }
    internal void Open(Guid id, XylCompiledMathModel model)
    {
        PersistGraphLayout(true); _session.Open(id, model); ResetGraph(); RestoreGraphLayout(id); Refresh(true);
        if (_showGraph) Avalonia.Threading.Dispatcher.UIThread.Post(_graphCanvas.FitAll, Avalonia.Threading.DispatcherPriority.Loaded);
    }
    internal void End() { _layoutContext = null; _resources = null; _commands = null; New(); }
    private void Run(Action action)
    { try { action(); } catch (Exception error) { ShowOperationError(error.Message); _status(error.Message); } }
    private static void Place(Grid grid, Control child, int row, int column)
    { SetRow(child, row); SetColumn(child, column); grid.Children.Add(child); }
    internal void HandleKeys(KeyEventArgs e)
    {
        if (IsSaveShortcut(e)) { e.Handled = true; Run(() => Save(false)); }
        else if (!ShortcutBlocked(e) && (MatchesShortcut("edit.undo", e) || IsRedoShortcut(e)))
        { e.Handled = true; Run(() => History(IsRedoShortcut(e))); }
    }
}