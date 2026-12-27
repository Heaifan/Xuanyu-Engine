using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyr;
using XuanYu.Editor.Xya;
using XuanYu.Editor.UI.Left;
using XuanYu.Runtime;
using XuanYu.World;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel : UserControl
{
    private XyrWorkflowDraft _draft => _active.Draft;
    private XyrWorkflowRegistry _registry;
    private readonly StackPanel _palette = new() { Spacing = EditorSpacing.None, Margin = new Thickness(EditorSpacing.Md, 0) },
        _rows = new() { Spacing = EditorSpacing.Xs, Focusable = true, Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs, EditorSpacing.Md, EditorSpacing.Md) };
    private readonly StackPanel _inspector = EditorInspectorStyles.CreateBody();
    private readonly TextBox _search = new() { PlaceholderText = "搜索指令…", Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs) };
    private readonly TextBlock _status = new() { Foreground = EditorTheme.TextSub, Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Micro),
        TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _paletteCount = Text(""), _workflowCount = Text("");
    private readonly HashSet<Guid> _collapsed = [];
    private readonly HashSet<string> _collapsedCategories = new(StringComparer.Ordinal);
    private Guid? _selected;
    private int _selectedLine;
    private Border? _selectedBorder;
    private readonly Border _blankDrop = new() { Background = Brushes.Transparent };
    private TextBox? _firstInspectorField, _commentField;
    private XyrWorkflowSlot? _insertion;
    private XyrWorkflowStep? _clipboard;
    internal Control Toolbar { get; }
    private readonly Action<string> _log;
    private readonly LogPanel _bottom;

    private readonly Func<WorldScene> _world;
    private readonly Func<IEnumerable<(Guid Id, string Name)>> _entities;

    internal XyrWorkflowPanel(ProjectResources resources, LeftProjectPanel assets, Action<string> log, LogPanel bottom,
        Func<WorldScene> world, Func<IEnumerable<(Guid Id, string Name)>> entities)
    {
        _resources = resources; _assets = assets; _log = log; _bottom = bottom;
        _world = world; _entities = entities;
        _registry = BuildProjectRegistry();
        _active.Draft.Registry = _registry;
        _documents.Add(_active);
        Toolbar = BuildToolbar(); Content = BuildLayout();
        _search.TextChanged += (_, _) => RefreshPalette();
        _rows.KeyDown += HandleKeys; KeyDown += HandleBreakpointKey;
        RefreshPalette(); RefreshEditor(); Notice("会话草稿 · 拖入指令或双击添加；可保存为机制资产。");
    }
    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new("*,Auto") };
        var columns = new Grid { ColumnDefinitions = new("*,6,300") };
        columns.ColumnDefinitions[0].MinWidth = 300; columns.ColumnDefinitions[2].MinWidth = 210;
        var palette = new Grid { RowDefinitions = new("Auto,Auto,*,Auto") };
        _paletteCount.Foreground = EditorTheme.TextSub; _paletteCount.Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Md, EditorSpacing.Md, 0);
        palette.Children.Add(_paletteCount); Grid.SetRow(_search, 1); palette.Children.Add(_search);
        var paletteScroll = new ScrollViewer { Content = _palette };
        Grid.SetRow(paletteScroll, 2); palette.Children.Add(paletteScroll);
        var hint = Hint("拖入工作流任意空白处，或双击添加。");
        hint.Margin = new Thickness(EditorSpacing.Lg, EditorSpacing.Sm); Grid.SetRow(hint, 3); palette.Children.Add(hint);
        Place(columns, EditorContainerLayout.Section("工作流", BuildWorkflowBody()), 0);
        Place(columns, Split(), 1);
        Place(columns, BuildRight(palette), 2);
        root.Children.Add(columns); Grid.SetRow(_status, 1); root.Children.Add(_status); return root;
    }
    private static GridSplitter Split() => new() { ResizeDirection = GridResizeDirection.Columns,
        ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true, Background = EditorTheme.Border };
    private static void Place(Grid grid, Control child, int column)
    { Grid.SetColumn(child, column); grid.Children.Add(child); }
    private void Notice(string text) { _status.Text = text; _log("[XYR/工作流] " + text); }
    private void Run(Action action)
    { try { action(); } catch (Exception error) { Notice(error.Message); } }
}