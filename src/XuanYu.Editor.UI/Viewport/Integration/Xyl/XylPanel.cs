using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel : Border
{
    private readonly ContentControl _resourceDock = new(), _workspace = new(), _workspaceTools = new();
    private readonly StackPanel _parameters = new() { Spacing = 0 }, _outputs = new() { Spacing = 0 };
    private readonly TextBox _name = new(), _description = new();
    private readonly TextBox _source = new() { AcceptsReturn = true, AcceptsTab = true,
        FontFamily = new FontFamily("Microsoft YaHei"), FontSize = 12, TextWrapping = TextWrapping.NoWrap };
    private readonly TextBlock _status = WorkspacePanelHeader.CreateLabel("");
    private readonly List<XylEditRow> _parameterRows = [], _outputRows = [];
    private readonly XylObjectPanel _objectPanel;
    private readonly Button[] _tabs = new Button[3];
    private Control _modelPanel = null!, _modelTools = null!, _experimentPanel = null!;
    private int _mode;
    private bool _syncing, _formDraft, _sourceInvalid;
    private string _sourceSnapshot = "";
    public Control Toolbar { get; }

    public XylPanel()
    {
        Background = EditorTheme.WindowBg;
        _objectPanel = new(Status);
        _compositePanel = new(Status, ShowModelEditor, NewUnifiedModel);
        _modelTools = BuildToolbar(); Toolbar = BuildWorkspaceToolbar();
        Child = BuildLayout();
        _name.TextChanged += (_, _) => { if (_name.Text != _document.Model.Definition.Name) MarkForm(); };
        _description.TextChanged += (_, _) => { if (_description.Text != _document.Model.Definition.Description) MarkForm(); };
        WireModelSource();
        AddHandler(KeyDownEvent, OnKeys, RoutingStrategies.Tunnel);
        Refresh(true); SwitchWorkspace(0);
    }
    internal void SetResourceDock(Control? dock)
    {
        _resourceDock.HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        _resourceDock.VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
        if (!ReferenceEquals(_resourceDock.Content, dock)) _resourceDock.Content = dock;
    }
    internal void BindObjectAssets(XuanYu.Editor.Xya.ProjectContext context, Left.LeftProjectPanel commands)
    { BindModelAssets(context, commands); if (_objectPanel.BindAssets(context, commands)) UpdateWorkspaceColumns(); }
    internal bool HasPendingObjectEdits => _cancelExperimentCopy is not null || _objectPanel.HasPendingEdits || HasPendingModelEdits || Experiment.HasPendingEdits;
    internal void SaveWorkspaceState(bool required = false)
    {
        CaptureWorkspaceWidths(); _objectPanel.PersistWorkspace(required);
        if (_mathActive) _mathPanel.PersistGraphLayout(required);
    }
    internal void OpenObjectAsset(string path)
    { if (GuardExperimentCopy()) return; SwitchWorkspace(0); _objectPanel.OpenAsset(path); }
    internal void OpenExperimentAsset(string path)
    { if (GuardExperimentCopy()) return; Experiment.OpenExperiment(path, () => SwitchWorkspace(2)); }
    internal void EndObjectSession() { _objectPanel.EndAssetSession(); EndModelSession(); }
    private void Status(string text) => _status.Text = "XYL · " + text;
    private void Run(Action action)
    {
        try { action(); } catch (Exception error) { Status(error.Message); }
    }
    private void RequireClean()
    {
        FlushModelSource();
        if (_sourceInvalid || _formDraft)
            throw new InvalidOperationException("请先修复或放弃当前草稿。");
    }
    private void MarkForm()
    {
        if (_syncing || _sourceInvalid) return;
        if ((_source.Text ?? "") != _sourceSnapshot) { FlushModelSource(); return; }
        _formDraft = true; _source.IsReadOnly = true;
        try { ApplyForm(); }
        catch (Exception error) { _modelResult.Text = "表格草稿无效；请修复后计算。"; ModelSourceFeedback("表格草稿无效：" + error.Message, true); }
    }
    private void Refresh(bool source)
    {
        _modelSourceTimer.Stop(); _activeModelRow = null;
        _syncing = true;
        try
        {
            var model = _document.Model.Definition;
            _name.Text = model.Name; _description.Text = model.Description;
            _parameterRows.Clear(); _outputRows.Clear(); _parameters.Children.Clear(); _outputs.Children.Clear();
            foreach (var p in model.Parameters) AddParameter(p);
            foreach (var o in model.Outputs) AddOutput(o);
            if (source) _source.Text = _document.Source;
            _sourceSnapshot = _source.Text ?? "";
            _formDraft = _sourceInvalid = false; _source.IsReadOnly = false; SetFormReadOnly(false);
        }
        finally { _syncing = false; }
        IndexModelSource(); RefreshModelViews();
        if (!source && _source.IsKeyboardFocusWithin) SelectModelFromSource();
        else RestoreModelSelection();
        ModelSourceFeedback("模型已同步 · " + _document.Model.Definition.Name, false);
    }
    private void SetFormReadOnly(bool value)
    {
        _name.IsReadOnly = _description.IsReadOnly = value;
        foreach (var row in _parameterRows.Concat(_outputRows)) row.SetReadOnly(value);
    }
}