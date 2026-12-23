using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private readonly ContentControl _projectBrowser = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch },
        _assetBrowser = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _legacyBrowserCaption = Hint("旧资源包 · 定义");
    private ResourceBrowserTabs? _browserTabs;
    private readonly string[] _browserQueries = ["", ""];
    private ResourceBrowserTree? _projectTree, _assetTree;
    private XysBrowserCatalog? _browserCatalog;
    private ProjectResources? _browserStorage;
    private bool _libraryPage, _switchingBrowser;
    private string? _browserCurrentPath;

    internal void BindResourceBrowser(ProjectResources storage, Action<string> open, LeftProjectPanel commands)
    {
        if (ReferenceEquals(_browserStorage, storage)) return;
        ResetResourceBrowser(); _browserStorage = storage;
        _projectTree = new(open); _assetTree = new(open);
        ConnectBrowserCommands(commands, open);
        _projectBrowser.Content = _projectTree; _assetBrowser.Content = _assetTree;
        ReloadResourceBrowser();
    }

    private Control BuildBrowserTabs()
    {
        return _browserTabs = new ResourceBrowserTabs(
            ["项目", "XYS 资产库"], index => SelectBrowser(index == 1));
    }

    private void SelectBrowser(bool library)
    {
        var selected = (_libraryPage ? _assetTree : _projectTree)?.SelectedTarget;
        _browserQueries[_libraryPage ? 1 : 0] = _search.Text ?? "";
        _libraryPage = library; _switchingBrowser = true;
        try { _search.Text = _browserQueries[library ? 1 : 0]; }
        finally { _switchingBrowser = false; }
        RefreshResourceView();
        var tree = library ? _assetTree : _projectTree;
        if (selected is { IsDirectory: false }) tree?.SelectFile(selected.Path, true);
        else if (HasIndependentAsset && _path is not null) tree?.SelectFile(_path, false);
    }

    private void ReloadResourceBrowser() => Run(() =>
    {
        if (_browserStorage is not null) _browserCatalog = new(_browserStorage);
        Refresh(false);
    });

    private void ResetResourceBrowser()
    {
        DisconnectBrowserCommands();
        _browserStorage = null; _browserCatalog = null; _browserCurrentPath = null;
        _projectTree = _assetTree = null; _projectBrowser.Content = _assetBrowser.Content = null;
        _browserQueries[0] = _browserQueries[1] = ""; _libraryPage = false;
        _switchingBrowser = true; try { _search.Text = ""; } finally { _switchingBrowser = false; }
        UpdateBrowserVisibility();
    }

    private void RefreshResourceView()
    {
        if (_switchingBrowser) return;
        RefreshResources();
        if (_browserCatalog is not null)
            RenderBrowser((_search.Text ?? "").Trim());
        UpdateBrowserVisibility();
    }

    private void UpdateBrowserVisibility()
    {
        _browserTabs?.Select(_libraryPage ? 1 : 0);
        _projectBrowser.IsVisible = !_libraryPage;
        _assetBrowser.IsVisible = _libraryPage;
        bool legacy = _libraryPage && !HasIndependentAsset &&
            (_packageId is not null || _document.CanUndo || _document.CanRedo || _browserCatalog is null);
        _legacyBrowserCaption.IsVisible = legacy && _browserCatalog is not null;
        _resources.IsVisible = legacy;
    }

    private void LocateInBrowser(string path, bool library)
    {
        SelectBrowser(library); _search.Text = "";
        (_libraryPage ? _assetTree : _projectTree)?.SelectFile(path, true);
    }
}
