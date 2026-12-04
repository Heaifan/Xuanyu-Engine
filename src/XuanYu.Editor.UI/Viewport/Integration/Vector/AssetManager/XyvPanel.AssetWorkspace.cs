using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Controls.Templates;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Control _vectorWorkspace = null!, _vectorToolbar = null!, _xysToolbarHost = null!;
    private XyaPanel? _assetWorkspace;
    private XysPanel? _entityWorkspace;
    private int _workspaceMode;
    private Grid _workspaceToolbar = null!;
    private readonly ComboBox _toolMode = new()
    {
        MinWidth = 164, Height = EditorControlStyles.Height,
        ItemsSource = new[] { "XYV 矢量动画", "XYA 资产管理", "XYS 实体编辑" }, SelectedIndex = 0
    };
    internal Func<Guid,bool>? AssetInUse { get; set; }
    private Control BuildAssetWorkspaceToolbar()
    {
        var row = _workspaceToolbar = new Grid { ColumnDefinitions = new("Auto,Auto,Auto,*"), ColumnSpacing = 4,
            VerticalAlignment = VerticalAlignment.Center };
        _toolMode.ItemTemplate = new FuncDataTemplate<string>((name, _) => ToolBrandIcon.Row(name ?? ""));
        ToolTip.SetTip(_toolMode, "切换工具工作区");
        row.Children.Add(_toolMode);
        _vectorToolbar = BuildModeToolbar(); Grid.SetColumn(_vectorToolbar, 1); row.Children.Add(_vectorToolbar);
        var returns = BuildXysReturnCommands(); Grid.SetColumn(returns, 2); row.Children.Add(returns);
        _xysToolbarHost = new ContentControl { IsVisible = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        Grid.SetColumn(_xysToolbarHost, 3); row.Children.Add(_xysToolbarHost);
        SizeChanged += (_, _) => ResizeXysToolbar();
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
                case 1: ShowAssetManager(); break;
                case 2: ShowEntityWorkspace(); break;
            }
        });
        if (_toolMode.SelectedIndex != _workspaceMode) _toolMode.SelectedIndex = _workspaceMode;
    }
    private void ShowAssetManager()
    {
        if (_workspaceMode == 0) { PrepareSourceEdit(); if (_animationMode) PauseAnimation(); }
        _assetWorkspace ??= new XyaPanel(_sharedLibrary, path => { ShowVectorWorkspace(); OpenLibraryAsset(path); },
            (path,open) => AssetTile(path,142,open), IsAssetReferenced, CreateSymbolPage, project: _projectResources);
        _assetWorkspace.Reload(); Child = _assetWorkspace; SetWorkspaceTabs(1);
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
        _xysAssetEdit = null;
        _entityWorkspace ??= new XysPanel(_sharedLibrary) { ProjectStorage = _projectResources };
        _entityWorkspace.EditAssetInVector = BeginXysAssetEdit;
        _entityWorkspace.RefreshAssetIcons();
        ((ContentControl)_xysToolbarHost).Content = _entityWorkspace.Toolbar;
        Child = _entityWorkspace; SetWorkspaceTabs(2);
    }
    private void ResizeXysToolbar() => _workspaceToolbar.Width = _workspaceMode == 2 && Bounds.Width > 0
        ? Math.Max(760, Bounds.Width - 8) : double.NaN;
    private void SetWorkspaceTabs(int mode)
    {
        _workspaceMode = mode; ResizeXysToolbar();
        _vectorToolbar.IsVisible = mode == 0; _xysToolbarHost.IsVisible = mode == 2;
        _xysReturnCommands.IsVisible = mode == 0 && _xysAssetEdit is not null;
        if (_toolMode.SelectedIndex != mode) _toolMode.SelectedIndex = mode;
    }
}