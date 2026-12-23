using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class ProjectResourceDock
{
    private bool Scene => _scope == ProjectResourceScope.World && _page == 0;
    private bool Detail => Scene && _runtime || _page == 1 &&
        _scope is ProjectResourceScope.Terrain or ProjectResourceScope.Simulation;
    private bool Library => _page == 1 && !Detail && _scope != ProjectResourceScope.World;
    private ProjectFileNode? _snapshot;
    internal bool ShowingDetail => _detail.IsVisible;

    internal void SetDetail(Control? content)
    {
        if (!ReferenceEquals(_detail.Content, content)) _detail.Content = content;
    }

    private void SelectLibraryPage(int page)
    {
        if (_page == page) return;
        _queries[_page] = _search.Text ?? "";
        _page = page;
        ShowPage();
    }

    private void ShowPage()
    {
        _switching = true;
        _browserTabs.Select(_page);
        _search.Text = _queries[_page];
        _fileButtons.IsVisible = !_runtime && !Detail;
        _range.IsVisible = !Library && !Detail && _scope is ProjectResourceScope.Terrain
            or ProjectResourceScope.Simulation or ProjectResourceScope.Graphics or ProjectResourceScope.Workflow;
        _detail.IsVisible = Detail;
        _treeScroll.IsVisible = !Library && !Detail;
        _graphicContent.IsVisible = Library && _scope == ProjectResourceScope.Graphics && _tiles;
        _treeView.IsVisible = _tileView.IsVisible = Library;
        TopToolRow.Paint(_treeView, !_tiles);
        TopToolRow.Paint(_tileView, _tiles);
        _libraryScroll.IsVisible = Library && !_graphicContent.IsVisible;
        _commands.SetWorldTree(Scene && !_runtime);
        ApplyScope();
        _switching = false;
        Search();
        if (Library && _commands.SelectedNode is { IsDirectory: false } selected)
            _libraryTree.SelectFile(selected.Path, true);
    }

    private void ApplyScope() => _commands.SetScope(
        _scope == ProjectResourceScope.World && !Scene || _range.IsVisible && _range.SelectedIndex == 1
            ? ProjectResourceScope.All : _scope);

    private void Search()
    {
        string query = (_search.Text ?? "").Trim();
        if (Detail)
        {
            if (_detail.Content is RuntimeEntityTree runtime) runtime.Search(query);
            if (_detail.Content is LeftTerrainPanel terrain) terrain.Search(query);
        }
        else _commands.SetResourceSearch(!Library || _scope == ProjectResourceScope.Graphics ? query : "");
        if (_libraryScroll.IsVisible)
        {
            _snapshot = _commands.Snapshot;
            RefreshLibrary(query);
        }
        if (ShowingThumbnails) _refreshGraphics?.Invoke();
        UpdateBrowser();
    }

    private void UpdateBrowser()
    {
        if (_switching) return;
        if (!ReferenceEquals(_snapshot, _commands.Snapshot))
        {
            _snapshot = _commands.Snapshot;
            if (_libraryScroll.IsVisible) RefreshLibrary((_search.Text ?? "").Trim());
        }
        _count.Text = _detail.IsVisible ? _detail.Content switch
        {
            RuntimeEntityTree runtime => $"运行实体 · {runtime.VisibleCount} / {runtime.EntityCount}",
            LeftTerrainPanel terrain => $"地形数据 · {terrain.VisibleCount} 项",
            _ => ""
        } : _libraryScroll.IsVisible ? $"{_assetCount} 项资产" : Scene ? _commands.SceneCount :
            ShowingThumbnails ? $"XYV · {_commands.GraphicCount} 项图形" : _commands.ProjectCount;
    }
}
