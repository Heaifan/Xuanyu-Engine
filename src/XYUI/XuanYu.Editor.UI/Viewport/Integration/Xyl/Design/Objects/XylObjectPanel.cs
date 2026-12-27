using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel : Grid
{
    private readonly XylObjectEditDocument _objects = new();
    private readonly HashSet<Guid> _expanded = [];
    private readonly StackPanel _objectHeader = new(), _rows = new(), _inspector = EditorInspectorStyles.CreateBody();
    private readonly ContentControl _empty = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly TextBlock _summary = new() { Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs), Foreground = EditorTheme.TextSub };
    private readonly TextBox _search = new() { PlaceholderText = "搜索对象及属性" };
    private readonly List<(Border Row, Guid Id, Guid? Property)> _rowViews = [];
    private readonly Action<string> _status;
    private Guid? _selected, _property;
    private bool _rendering;
    public Control Toolbar { get; }

    public XylObjectPanel(Action<string> status, bool experimentCopy = false)
    {
        _status = status; _experimentCopy = experimentCopy; Focusable = true;
        ColumnDefinitions = new("*,6,*,6,240");
        ColumnDefinitions[0].MinWidth = 0; ColumnDefinitions[4].MinWidth = 220;
        Toolbar = BuildTools();
        var body = new Grid { RowDefinitions = new("Auto,Auto,Auto,*"), ClipToBounds = true };
        var header = new StackPanel { Spacing = EditorSpacing.Micro, Children = { _summary, _professionalTools } };
        _professionalTools.Margin = new Thickness(EditorSpacing.Sm, 0, EditorSpacing.Sm, EditorSpacing.Xs);
        body.Children.Add(header);
        _search.Margin = new Thickness(EditorSpacing.Sm, 0, EditorSpacing.Sm, EditorSpacing.Xs);
        _search.BorderBrush = XylExperimentPalette.Object.Border;
        Grid.SetRow(_search, 1); body.Children.Add(_search);
        var headings = Cells(); headings.Background = XylExperimentPalette.Zebra; headings.MinHeight = 26; headings.Margin = new Thickness(EditorSpacing.Sm, 0, EditorSpacing.Sm, 0);
        Cell(headings, Caption("属性名称"), 0); Cell(headings, Caption("类型"), 1);
        Cell(headings, Caption("数值"), 2); Cell(headings, Caption("单位"), 3);
        Grid.SetRow(headings, 2); body.Children.Add(headings);
        var scroll = EditorInspectorStyles.Scroll(_rows);
        scroll.Margin = new Thickness(EditorSpacing.Sm, 0, EditorSpacing.Sm, 0);
        Grid.SetRow(scroll, 3); body.Children.Add(scroll);
        _empty.Margin = new Thickness(EditorSpacing.Sm, 0, EditorSpacing.Sm, 0);
        Grid.SetRow(_empty, 3); body.Children.Add(_empty);
        Children.Add(BuildEditorArea(XylWorkspaceVisuals.Pane("对象工作台", "Types/xyl-object", body, XylExperimentPalette.Object)));
        Grid.SetColumn(_sourceSplit, 1); Children.Add(_sourceSplit);
        Grid.SetColumn(_sourceView, 2); Children.Add(_sourceView);
        var split = new GridSplitter { ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
            ShowsPreview = true, Background = EditorTheme.Border };
        split.PointerEntered += (_, _) => split.Background = XylExperimentPalette.Object.Accent;
        split.PointerExited += (_, _) => split.Background = EditorTheme.Border;
        _inspectorSplit = split; Grid.SetColumn(split, 3); Children.Add(split);
        var inspector = BuildRight();
        Grid.SetColumn(inspector, 4); Children.Add(inspector);
        _search.TextChanged += (_, _) => RenderRows();
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (IsSaveShortcut(e))
            { e.Handled = true; if (_experimentCopy) Run(ApplyExperimentCopy); else Run(SaveSelected); }
            else if (!ShortcutBlocked(e) && MatchesShortcut("edit.search", e))
            { e.Handled = true; _search.Focus(); }
            else if (!e.Handled && (!IsShortcutTextInput(e) || (_fieldPending?.Invoke() == false && e.Source is TextBox field && field != _search))
                && (MatchesShortcut("edit.undo", e) || IsRedoShortcut(e)))
            { e.Handled = true; Run(() => ObjectHistory(IsRedoShortcut(e))); }
        }, RoutingStrategies.Tunnel);
        RenderRows(); Inspect(); SyncObjectSource(); SetViewMode(1);
    }
    private void Run(Action action)
    {
        try { action(); } catch (Exception error) { _status(error.Message); }
    }
    private static Grid Cells() => XylWorkspaceVisuals.TableCells("1.6*,0.9*,1.4*,0.8*");
    private static void Cell(Grid grid, Control child, int column)
    { Grid.SetColumn(child, column); grid.Children.Add(child); }
    private static TextBlock Caption(string text) => XylWorkspaceVisuals.TableCaption(text);
}