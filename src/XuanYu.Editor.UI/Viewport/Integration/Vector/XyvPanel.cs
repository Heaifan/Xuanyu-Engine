using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel : Border
{
    private readonly XyvPageBook _pages = new(NewDocument());
    private XyvDocument _document => _pages.Current.Document;
    private readonly XyvLayerList _layers = new();
    private XyvDocument? _shownDocument;
    private readonly ContentControl _thumbnail = new();
    private readonly ContentControl _leftMode = new(), _rightMode = new();
    private readonly TextBlock _status = WorkspacePanelHeader.CreateLabel("");
    private readonly Button _fill = new(), _stroke = new();
    private readonly TextBox _lineWidth = new();
    private float _dx = 5, _dy;
    private readonly Button _undo = new() { Content = "撤销" }, _redo = new() { Content = "重做" };
    private readonly Button _vector = new() { Content = "矢量编辑" }, _animation = new() { Content = "骨骼动画" };
    private readonly XyvCanvas _canvas = new();
    private readonly Button _zoom = new() { Content = "100%" };
    private readonly Grid _body = new() { RowDefinitions = new("*,0,0") };
    private readonly StackPanel _toolbar = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    public Control Toolbar { get; }
    private readonly StackPanel _drawing = new() { Spacing = 4 };
    private readonly Control _library, _properties, _rig, _rigProperties, _timeline;
    private readonly GridSplitter _timelineSplit = Split(GridResizeDirection.Rows);

    public XyvPanel()
    {
        Background = EditorTheme.WindowBg;
        _library = BuildLibrary(); _properties = BuildInspector();
        _rig = BuildRig(); _rigProperties = BuildRigInspector(); _timeline = BuildTimeline();
        BuildToolbar(_toolbar); BuildDrawingTools();
        Toolbar = BuildModeToolbar();
        Child = BuildLayout();
        _vector.Click += (_, _) => SetMode(false);
        _animation.Click += (_, _) => Run(() => { if (!_animationMode) { PrepareEdit(); SetMode(true); } });
        _canvas.ViewChanged += () => _zoom.Content = $"{_canvas.ZoomPercent:G4}%";
        WireSourcePreview();
        WireCanvasEditing();
        SetMode(false); Refresh(-1); RefreshPageTabs();
    }

    private void BuildToolbar(Panel bar)
    {
        Add(bar, "新建", AddBlankPage);
        var open = new Button { Content = "打开 SVG" };
        open.Click += async (_, _) => await OpenAsync(); bar.Children.Add(open);
        var save = new Button { Content = "导出新 SVG" };
        save.Click += async (_, _) => await ExportAsync(); bar.Children.Add(save);
        _undo.Click += (_, _) => RunHistory(false);
        _redo.Click += (_, _) => RunHistory(true);
        bar.Children.Add(_undo); bar.Children.Add(_redo);
        var grid = new Button { Content = "网格" };
        grid.Click += (_, _) => { _canvas.ToggleGrid(); TopToolRow.Paint(grid, _canvas.ShowGrid); };
        bar.Children.Add(grid);
        var snap = new Button { Content="吸附" };
        snap.Click += (_,_) => { _canvas.SnapEnabled=!_canvas.SnapEnabled; TopToolRow.Paint(snap,_canvas.SnapEnabled); };
        bar.Children.Add(snap); Add(bar,"编组",GroupSelected);
        Add(bar, "绘制验证", () => { if (TopLevel.GetTopLevel(this) is Window owner) new XyvAvaloniaProbeWindow().Show(owner); });
        foreach (var button in bar.Children.OfType<Button>()) StyleButton(button);
        TopToolRow.Paint(grid, _canvas.ShowGrid);
    }

    private void Refresh(int selected)
    {
        ShowDocument(_document, selected, !ReferenceEquals(_shownDocument, _document));
        _shownDocument = _document;
        SyncSource(); NavigateSource(selected);
    }

    private void ShowDocument(XyvDocument document, int selected, bool reset = false)
    {
        var drawing = document.Visual as XyvNativeScene;
        _canvas.SetDocument(document.ViewBox, drawing, reset);
        _canvas.SetInteractionDocument(document);
        _layers.SetLayers(document, selected);
        _thumbnail.Content = drawing is not { HasDrawable: true } ? Hint("暂无图形") : new XyvThumbnail(drawing) { Width = 96, Height = 96, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    private void Add(Panel panel, string label, Action action)
    {
        var button = new Button { Content = label };
        StyleButton(button); button.Click += (_, _) => Run(action); panel.Children.Add(button);
    }

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception error) { _status.Text = $"XYV：{error.Message}"; }
    }
}