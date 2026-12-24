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
        FontFamily = EditorFontStyles.Code, FontSize = EditorFontStyles.CodeBody, TextWrapping = TextWrapping.NoWrap };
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
        WireLegacyCommit(_name); WireLegacyCommit(_description);
        WireModelSource();
        AddHandler(KeyDownEvent, OnKeys, RoutingStrategies.Bubble);
        Refresh(true); SwitchWorkspace(0);
    }
    private XylResourceBrowser? _browser;
    internal void SetResourceDock(Control? dock)
    {
        _resourceDock.HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        _resourceDock.VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
        if (dock is not Left.ProjectResourceDock resourceDock || _modelResources is null)
        { _browser?.Suspend(); _resourceDock.Content = null; return; }
        _browser ??= new XylResourceBrowser(_modelResources, resourceDock.Commands, Status, RequireCleanFileOperation);
        _browser.Resume();
        if (!ReferenceEquals(_resourceDock.Content, _browser)) _resourceDock.Content = _browser;
    }
    private void RequireCleanFileOperation()
    {
        if (!HasPendingObjectEdits) return;
        const string message = "XYL 有未保存编辑或实验正在运行，请先保存或结束编辑。";
        Status(message); throw new InvalidOperationException(message);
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
    internal void EndObjectSession() { _browser?.End(); _browser = null; _objectPanel.EndAssetSession(); EndModelSession(); }
    private void Status(string text) => _status.Text = "XYL · " + text;
    private void Run(Action action)
    {
        try { action(); } catch (Exception error) { Status(error.Message); }
    }
}