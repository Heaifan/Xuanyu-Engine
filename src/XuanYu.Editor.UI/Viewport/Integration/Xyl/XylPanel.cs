using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel : Border
{
    private readonly XylEditDocument _document = new();
    private readonly ContentControl _resourceDock = new(), _workspace = new(), _workspaceTools = new();
    private readonly StackPanel _parameters = new() { Spacing = 6 }, _outputs = new() { Spacing = 6 };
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
        _objectPanel = new(Status); _modelTools = BuildToolbar(); Toolbar = BuildWorkspaceToolbar();
        Child = BuildLayout();
        _name.TextChanged += (_, _) => { if (_name.Text != _document.Model.Definition.Name) MarkForm(); };
        _description.TextChanged += (_, _) => { if (_description.Text != _document.Model.Definition.Description) MarkForm(); };
        _source.TextChanged += (_, _) => OnSourceChanged();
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
    { if (_objectPanel.BindAssets(context, commands)) UpdateWorkspaceColumns(); }
    internal bool HasPendingObjectEdits => _objectPanel.HasPendingEdits;
    internal void SaveWorkspaceState(bool required = false) { CaptureWorkspaceWidths(); _objectPanel.PersistWorkspace(required); }
    internal void OpenObjectAsset(string path) { SwitchWorkspace(0); _objectPanel.OpenAsset(path); }
    internal void EndObjectSession() => _objectPanel.EndAssetSession();
    private void Status(string text) => _status.Text = "XYL · " + text;
    private void Run(Action action)
    {
        try { action(); } catch (Exception error) { Status(error.Message); }
    }
    private void RequireClean()
    {
        if (_sourceInvalid || _formDraft)
            throw new InvalidOperationException("请先应用或放弃当前草稿。");
    }
    private void MarkForm()
    {
        if (_syncing || _sourceInvalid) return;
        _formDraft = true; _source.IsReadOnly = true; Status("表单草稿：应用后同步 JSON。");
    }
    private void Refresh(bool source)
    {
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
        Status("模型已同步 · " + _document.Model.Definition.Name);
    }
    private void SetFormReadOnly(bool value)
    {
        _name.IsReadOnly = _description.IsReadOnly = value;
        foreach (var row in _parameterRows.Concat(_outputRows)) row.SetReadOnly(value);
    }
    private void OnKeys(object? sender, KeyEventArgs e)
    {
        if (_mode != 1 || (e.KeyModifiers & KeyModifiers.Control) == 0) return;
        if (e.Key == Key.Z) { e.Handled = true; Run(() => History((e.KeyModifiers & KeyModifiers.Shift) != 0)); }
        else if (e.Key == Key.Y) { e.Handled = true; Run(() => History(true)); }
    }
}