using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel : Border
{
    private readonly XyvPageBook _pages = new(NewDocument());
    private XyvDocument _document => _pages.Current.Document;
    private readonly XyvLayerList _layers = new();
    private XyvDocument? _shownDocument;
    private readonly ContentControl _leftMode = new(), _rightMode = new();
    private readonly TextBlock _status = WorkspacePanelHeader.CreateLabel("");
    private readonly Button _fill = new(), _stroke = new();
    private readonly TextBox _lineWidth = new();
    private readonly Button _undo = new() { Content = "撤销" }, _redo = new() { Content = "重做" };
    private readonly Button _vector = new() { Content = "矢量编辑" }, _animation = new() { Content = "骨骼动画" };
    private readonly XyvCanvas _canvas = new();
    private readonly Button _zoom = new() { Content = "100%" };
    private readonly Grid _body = new() { RowDefinitions = new("*,0,0") };
    private readonly StackPanel _toolbar = new() { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
    public Control Toolbar { get; }
    private readonly StackPanel _drawing = new() { Spacing = EditorSpacing.Xs };
    private readonly Control _library, _properties, _rig, _rigProperties, _timeline;
    private readonly GridSplitter _timelineSplit = Split(GridResizeDirection.Rows);
    private ProjectResources? _projectResources;
    internal ProjectResources? ProjectStorage => _projectResources;

    public XyvPanel(ProjectResources? resources = null)
    {
        _projectResources = resources;
        resources?.Graphics.EnsureTypedRoots();
        Background = EditorTheme.WindowBg;
        _library = BuildLibrary(); _properties = BuildInspector();
        _rig = BuildRig(); _rigProperties = BuildRigInspector(); _timeline = BuildTimeline();
        BuildToolbar(_toolbar); BuildDrawingTools();
        Toolbar = BuildAssetWorkspaceToolbar();
        _vectorWorkspace = BuildLayout(); Child = _vectorWorkspace;
        _vector.Click += (_, _) => SetMode(false);
        _animation.Click += (_, _) => Run(() => { if (!_animationMode) { PrepareEdit(); SetMode(true); } });
        _canvas.ViewChanged += () => _zoom.Content = $"{_canvas.ZoomPercent:G4}%";
        WireSourcePreview();
        WireCanvasEditing();
        _canvas.LayerMenuRequested+=action=>Run(()=>RunLayerMenu(action)); WireLayerClipboard();
        SetMode(false); Refresh(-1); RefreshPageTabs();
        if (resources is null)
        {
            Child = null;
            Toolbar.IsVisible = false;
        }
    }

    internal void EndProject()
    {
        _projectResources = null;
        _entityWorkspace?.EndProject();
        _sourceTimer.Stop(); PauseAnimation(); SetProjectDock(null);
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
        _bindingLayers = true;
        try { _layers.SetLayers(document, selected); }
        finally { _bindingLayers = false; }
        ApplyLayerFocus();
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