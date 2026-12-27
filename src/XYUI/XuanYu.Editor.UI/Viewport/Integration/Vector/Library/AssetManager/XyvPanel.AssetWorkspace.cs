using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Control _vectorWorkspace = null!, _vectorToolbar = null!;
    private XysPanel? _entityWorkspace;
    private XylPanel? _labWorkspace;
    private int _workspaceMode;
    private readonly ComboBox _toolMode = TopToolRow.CreateProfessionalSelector(0);
    internal Func<Guid,bool>? AssetInUse { get; set; }
    internal Action<int>? NavigateToolRequested { get; set; }
    private Control BuildAssetWorkspaceToolbar()
    {
        var row = new Grid { ColumnDefinitions = new("176,Auto,Auto"), ColumnSpacing = EditorSpacing.Xs,
            VerticalAlignment = VerticalAlignment.Center };
        _toolMode.Height = 28;
        row.Children.Add(TopToolRow.CreateWorkspaceEntryHost(_toolMode));
        _vectorToolbar = BuildModeToolbar(); Grid.SetColumn(_vectorToolbar, 1); row.Children.Add(_vectorToolbar);
        var returns = BuildXysReturnCommands(); Grid.SetColumn(returns, 2); row.Children.Add(returns);
        _toolMode.SelectionChanged += (_, _) => ChangeToolWorkspace();
        return row;
    }
    private void ChangeToolWorkspace()
    {
        int mode = _toolMode.SelectedIndex;
        if (_projectResources is null || mode < 0 || mode == _workspaceMode) return;
        Run(() =>
        {
            switch (mode)
            {
                case 0: ShowVectorWorkspace(); break;
                case 1: NavigateProjectWorkspace(); break;
                case 2: ShowEntityWorkspace(); break;
                case 3: ShowLabWorkspace(); break;
                case 4:
                    if (_workspaceMode == 0) { PrepareSourceEdit(); if (_animationMode) PauseAnimation(); }
                    NavigateToolRequested?.Invoke(4); break;
            }
        });
        if (_toolMode.SelectedIndex != _workspaceMode) _toolMode.SelectedIndex = _workspaceMode;
    }
    private void NavigateProjectWorkspace()
    {
        if (_workspaceMode == 0) { PrepareSourceEdit(); if (_animationMode) PauseAnimation(); }
        _toolMode.SelectedIndex = _workspaceMode;
        NavigateToolRequested?.Invoke(1);
    }
    internal void SelectToolWorkspace(int mode)
    {
        _toolMode.SelectedIndex = mode;
        if (!IsVisible || _workspaceMode != mode) return;
        if (mode == 0) _canvas.Focus(); else Focus();
    }
    private void ShowVectorWorkspace()
    {
        Child = _vectorWorkspace; SetWorkspaceTabs(0); RefreshLibrary();
    }
    private void ShowEntityWorkspace()
    {
        if (_workspaceMode == 0) { PrepareSourceEdit(); if (_animationMode) PauseAnimation(); }
        ReturnToEntityWorkspace();
    }
    private void ReturnToEntityWorkspace()
    {
        NavigateToolRequested?.Invoke(2);
    }
    internal XysPanel GetWorldEntityWorkspace()
    {
        _xysAssetEdit = null; _xysReturnCommands.IsVisible = false;
        _entityWorkspace ??= new XysPanel(_sharedLibrary) { ProjectStorage = _projectResources };
        _entityWorkspace.EditAssetInVector = BeginXysAssetEdit;
        _entityWorkspace.RefreshAssetIcons();
        return _entityWorkspace;
    }
    private void ShowLabWorkspace()
    {
        if (_workspaceMode == 0) { PrepareSourceEdit(); if (_animationMode) PauseAnimation(); }
        NavigateToolRequested?.Invoke(3);
    }
    internal XylPanel GetSimulationLabWorkspace() => _labWorkspace ??= new XylPanel();

    private void SetWorkspaceTabs(int mode)
    {
        _workspaceMode = mode;
        _vectorToolbar.IsVisible = mode == 0;
        _xysReturnCommands.IsVisible = mode == 0 && _xysAssetEdit is not null;
        if (_toolMode.SelectedIndex != mode) _toolMode.SelectedIndex = mode;
    }
}